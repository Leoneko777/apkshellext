using System;
using System.Collections.Generic;
using System.IO;
using ICSharpCode.SharpZipLib.Zip;

namespace ApkQuickReader {
    // Extract only the launchable base APK from a compound Android package
    // (.xapk / .apks / .apkm). The existing APK parser handles all
    // manifest/resource/image decoding.
    //
    // The shell can ask for the same file many times in one right-click (app name,
    // rename preview, menu icon) and on every icon/info-tip request. Extracting the
    // full base APK each time made .apks feel very slow, so the last few extractions
    // are kept on disk (per process) and reused until the source file changes.
    public sealed class ApkBundleReader : ApkReader {
        private const int MaxCacheEntries = 4;
        private static readonly object CacheLock = new object();
        private static readonly List<CacheEntry> Cache = new List<CacheEntry>();

        private sealed class CacheEntry {
            public string SourcePath;
            public long Length;
            public DateTime LastWriteTimeUtc;
            public string ExtractedPath;
        }

        static ApkBundleReader() {
            AppDomain.CurrentDomain.ProcessExit += (s, e) => ClearCache();
        }

        public ApkBundleReader(string filename) : base(OpenExtracted(filename), true) {
            FileName = filename;
        }

        public ApkBundleReader(Stream packageStream) : base(ExtractFromStream(packageStream), true) {
        }

        // Returns a fresh, read-only stream over the cached extracted base APK.
        private static Stream OpenExtracted(string path) {
            FileInfo info = new FileInfo(path);
            if (!info.Exists)
                throw new FileNotFoundException("Bundle not found", path);
            long length = info.Length;
            DateTime stamp = info.LastWriteTimeUtc;

            string extractedPath = null;
            lock (CacheLock) {
                foreach (CacheEntry e in Cache) {
                    if (Matches(e, path, length, stamp) && File.Exists(e.ExtractedPath)) {
                        extractedPath = e.ExtractedPath;
                        break;
                    }
                }
            }

            if (extractedPath == null) {
                string fresh = ExtractToFile(path);
                lock (CacheLock) {
                    CacheEntry existing = null;
                    foreach (CacheEntry e in Cache) {
                        if (Matches(e, path, length, stamp) && File.Exists(e.ExtractedPath)) {
                            existing = e;
                            break;
                        }
                    }
                    if (existing != null) {
                        // Another thread populated it while we were extracting.
                        TryDelete(fresh);
                        extractedPath = existing.ExtractedPath;
                    } else {
                        // Drop stale entries for the same source (file was replaced).
                        for (int i = Cache.Count - 1; i >= 0; i--) {
                            if (string.Equals(Cache[i].SourcePath, path, StringComparison.OrdinalIgnoreCase)) {
                                TryDelete(Cache[i].ExtractedPath);
                                Cache.RemoveAt(i);
                            }
                        }
                        while (Cache.Count >= MaxCacheEntries) {
                            TryDelete(Cache[0].ExtractedPath);
                            Cache.RemoveAt(0);
                        }
                        Cache.Add(new CacheEntry {
                            SourcePath = path,
                            Length = length,
                            LastWriteTimeUtc = stamp,
                            ExtractedPath = fresh
                        });
                        extractedPath = fresh;
                    }
                }
            }

            return new FileStream(extractedPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        }

        private static bool Matches(CacheEntry e, string path, long length, DateTime stamp) {
            return string.Equals(e.SourcePath, path, StringComparison.OrdinalIgnoreCase)
                && e.Length == length
                && e.LastWriteTimeUtc == stamp;
        }

        private static string ExtractToFile(string path) {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete)) {
                using (FileStream extracted = ExtractCore(stream, FileOptions.None)) {
                    return extracted.Name;
                }
            }
        }

        private static Stream ExtractFromStream(Stream packageStream) {
            return ExtractCore(packageStream, FileOptions.DeleteOnClose);
        }

        private static FileStream ExtractCore(Stream packageStream, FileOptions options) {
            if (packageStream == null || !packageStream.CanSeek)
                throw new InvalidDataException("The bundle must be a seekable ZIP stream");

            long originalPosition = packageStream.Position;
            try {
                packageStream.Position = 0;
                // The underlying file/COM stream remains owned by its caller,
                // including when the ZIP constructor throws.
                using (var borrowed = new ApkReader.BorrowedStream(packageStream))
                using (var zip = new ZipFile(borrowed)) {
                    zip.IsStreamOwner = false;
                    ZipEntry mainEntry = FindBaseApk(zip);
                    if (mainEntry == null)
                        throw new InvalidDataException("No APK file was found inside the bundle");

                    string tempPath = Path.Combine(Path.GetTempPath(),
                        "ApkShellext_" + Guid.NewGuid().ToString("N") + ".apk");
                    FileStream extracted = new FileStream(tempPath, FileMode.CreateNew,
                        FileAccess.ReadWrite, FileShare.Read, 81920, options);
                    try {
                        using (Stream nestedApk = zip.GetInputStream(mainEntry))
                            nestedApk.CopyTo(extracted);
                        extracted.Position = 0;
                        return extracted;
                    } catch {
                        extracted.Dispose();
                        TryDelete(tempPath);
                        throw;
                    }
                }
            } finally {
                packageStream.Position = originalPosition;
            }
        }

        private static void ClearCache() {
            lock (CacheLock) {
                foreach (CacheEntry e in Cache)
                    TryDelete(e.ExtractedPath);
                Cache.Clear();
            }
        }

        private static void TryDelete(string path) {
            try {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            } catch { }
        }

        private static ZipEntry FindBaseApk(ZipFile zip) {
            ZipEntry chosen = null;
            int chosenPriority = -1;
            foreach (ZipEntry entry in zip) {
                if (!entry.IsFile)
                    continue;
                string normalized = entry.Name.Replace('\\', '/');
                if (!normalized.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                    continue;
                string fileName = normalized.Substring(normalized.LastIndexOf('/') + 1);
                int priority = 20;
                if (fileName.Equals("base.apk", StringComparison.OrdinalIgnoreCase))
                    priority = 100;
                else if (fileName.Equals("base-master.apk", StringComparison.OrdinalIgnoreCase))
                    priority = 90;
                else if (fileName.Equals("standalone.apk", StringComparison.OrdinalIgnoreCase))
                    priority = 80;
                else if (fileName.Equals("main.apk", StringComparison.OrdinalIgnoreCase))
                    priority = 70;
                else if (fileName.StartsWith("split_", StringComparison.OrdinalIgnoreCase) ||
                         fileName.StartsWith("config.", StringComparison.OrdinalIgnoreCase))
                    priority = 0;

                if (priority > chosenPriority) {
                    chosen = entry;
                    chosenPriority = priority;
                }
            }
            return chosen;
        }
    }
}
