using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace DesinstaladorCompleto
{
    /// <summary>Arquivos que o Windows Installer registrou para um produto e para todos os outros.</summary>
    internal class MsiFiles
    {
        public readonly List<string> Own = new List<string>();
        public readonly List<string> Others = new List<string>();
    }

    /// <summary>
    /// Muitos programas MSI não informam a pasta de instalação nem o ícone na entrada de desinstalação. O próprio
    /// Windows Installer, porém, guarda o caminho de cada componente instalado: é dali que sai a pasta e os executáveis.
    /// Precisa ser lido ANTES da desinstalação, porque o registro some junto com o programa.
    /// </summary>
    internal static class MsiInfo
    {
        private const string UserData = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData";

        /// <summary>"{12345678-ABCD-...}" → formato embaralhado que o Windows Installer usa no registro.</summary>
        public static string PackGuid(string guid)
        {
            string g = (guid ?? "").Trim('{', '}').Replace("-", "").ToUpperInvariant();
            if (g.Length != 32) return null;
            var r = new char[32];
            int[] blocks = { 8, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2 };
            int pos = 0;
            foreach (int len in blocks)
            {
                for (int i = 0; i < len; i++) r[pos + i] = g[pos + len - 1 - i];
                pos += len;
            }
            return new string(r);
        }

        public static MsiFiles Read(string productGuid)
        {
            var result = new MsiFiles();
            string packed = PackGuid(productGuid);
            if (packed == null) return result;
            using (RegistryKey root = RegUtil.Open(RegistryHive.LocalMachine, UserData))
            {
                foreach (string sid in RegUtil.SubKeyNames(root))
                {
                    // Restos de produtos já removidos não contam como "outro programa usa esta pasta"
                    var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (RegistryKey products = RegUtil.OpenSub(root, sid + @"\Products"))
                        foreach (string product in RegUtil.SubKeyNames(products)) installed.Add(product);

                    using (RegistryKey comps = RegUtil.OpenSub(root, sid + @"\Components"))
                    {
                        foreach (string comp in RegUtil.SubKeyNames(comps))
                        {
                            using (RegistryKey k = RegUtil.OpenSub(comps, comp))
                            {
                                foreach (string product in RegUtil.ValueNames(k))
                                {
                                    string path = FilePath(RegUtil.GetString(k, product));
                                    if (path == null) continue;
                                    if (string.Equals(product, packed, StringComparison.OrdinalIgnoreCase)) result.Own.Add(path);
                                    else if (installed.Contains(product)) result.Others.Add(path);
                                }
                            }
                        }
                    }
                }
            }
            return result;
        }

        /// <summary>Só caminhos de arquivo ("C:\..." ou "C?\...", usado em arquivos compartilhados); chaves do registro ("02:\...") ficam de fora.</summary>
        private static string FilePath(string raw)
        {
            if (string.IsNullOrEmpty(raw) || raw.Length < 4 || !char.IsLetter(raw[0]) || raw[2] != '\\') return null;
            if (raw[1] != ':' && raw[1] != '?') return null;
            return raw[0] + ":" + raw.Substring(2);
        }

        /// <summary>
        /// Escolhe a pasta de instalação a partir dos arquivos do produto: a pasta (dentro de Arquivos de Programas, AppData...)
        /// que concentra mais componentes. Devolve null se for uma pasta genérica ou se outro produto também instalou algo nela.
        /// </summary>
        public static string ChooseInstallDir(MsiFiles files, IEnumerable<string> roots, Func<string, bool> isProgramName, Func<string, bool> isPublisherName, Func<string, bool> isAcceptable)
        {
            List<string> rootList = roots.Where(r => r != null).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(r => r.Length).ToList();
            var groups = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in files.Own)
            {
                string dir = DirOf(f);
                if (dir == null || PathUtil.IsSameOrUnder(dir, Folders.WinDir)) continue;
                string root = rootList.FirstOrDefault(r => PathUtil.IsStrictlyUnder(dir, r)) ?? Path.GetPathRoot(dir).TrimEnd('\\');
                string top = NextSegment(root, dir);
                if (top == null || !isAcceptable(top)) continue;
                List<string> g;
                if (!groups.TryGetValue(top, out g)) groups[top] = g = new List<string>();
                g.Add(dir);
            }
            if (groups.Count == 0) return null;

            KeyValuePair<string, List<string>> best = groups.OrderByDescending(g => g.Value.Count).ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase).First();
            string current = best.Key;
            List<string> dirs = best.Value;
            while (true)
            {
                string name = PathUtil.FileName(current);
                if (isProgramName(name)) break;
                bool hasFiles = dirs.Any(d => string.Equals(d, current, StringComparison.OrdinalIgnoreCase));
                bool generic = SafetyGuard.IsGeneric(NameUtil.NormalizeName(name));
                if (hasFiles)
                {
                    if (generic) return null;
                    break;
                }
                // Sem arquivos próprios: é a pasta do editor (ou um nível intermediário); desce para a do programa
                List<IGrouping<string, string>> children = dirs.GroupBy(d => NextSegment(current, d), StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Count()).ToList();
                bool mustDescend = generic || isPublisherName(name);
                string child = children[0].Key;
                bool childGeneric = SafetyGuard.IsGeneric(NameUtil.NormalizeName(PathUtil.FileName(child)));
                if (!mustDescend && (children.Count > 1 || childGeneric)) break;
                current = child;
                dirs = children[0].ToList();
            }
            if (!isAcceptable(current)) return null;
            string chosen = current;
            if (files.Others.Any(o => PathUtil.IsSameOrUnder(DirOf(o), chosen))) return null;   // pasta dividida com outro produto
            return chosen;
        }

        private static string DirOf(string file)
        {
            return file.EndsWith("\\") ? PathUtil.Normalize(file) : PathUtil.Parent(file);
        }

        private static string NextSegment(string root, string dir)
        {
            if (!PathUtil.IsStrictlyUnder(dir, root)) return null;
            int end = dir.IndexOf('\\', root.Length + 1);
            return end < 0 ? dir : dir.Substring(0, end);
        }
    }
}
