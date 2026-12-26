using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SpiceSharpGUI.Windows.Logic
{
    public static class RecentFilesService
    {
        private const int MaxRecentFiles = 10;

        private static string GetStorePath()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var folder = Path.Combine(appData, "SpiceSharpGUI");
            return Path.Combine(folder, "recent_files.txt");
        }

        public static List<string> Load()
        {
            try
            {
                var path = GetStorePath();
                if (!File.Exists(path))
                {
                    return new List<string>();
                }

                return File.ReadAllLines(path)
                    .Where(line => !string.IsNullOrWhiteSpace(line) && File.Exists(line))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(MaxRecentFiles)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        public static List<string> Add(string filePath)
        {
            var list = Load();
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                list.RemoveAll(p => string.Equals(p, filePath, StringComparison.OrdinalIgnoreCase));
                list.Insert(0, filePath);
                if (list.Count > MaxRecentFiles)
                {
                    list = list.Take(MaxRecentFiles).ToList();
                }

                Save(list);
            }

            return list;
        }

        public static void Clear()
        {
            Save(new List<string>());
        }

        private static void Save(IEnumerable<string> files)
        {
            try
            {
                var path = GetStorePath();
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllLines(path, files);
            }
            catch
            {
                // Ignore persistence errors (e.g., restricted environments)
            }
        }
    }
}
