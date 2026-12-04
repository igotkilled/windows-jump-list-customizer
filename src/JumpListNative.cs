using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JumpListCustomizerApp
{
    public class SteamGameEntry
    {
        public string AppId { get; set; }
        public string Name { get; set; }
        public string IconPath { get; set; }
        public long LastPlayed { get; set; }
    }

    public class SteamJumpListResult
    {
        public uint MinSlots { get; set; }
        public int AddedCount { get; set; }
        public int SkippedRemovedCount { get; set; }
    }

    public class JumpListItemInfo
    {
        public string Title { get; set; }
        public string TargetPath { get; set; }
        public string Arguments { get; set; }
        public string IconPath { get; set; }
        public string SourceType { get; set; }
        public string FilePath { get; set; }
        public int Offset { get; set; }
        public int Length { get; set; }
        public byte[] RawLnkBytes { get; set; }

        public string GetUniqueKey()
        {
            return (Title ?? "").Trim() + "|" + (TargetPath ?? "").Trim() + "|" + (Arguments ?? "").Trim();
        }
    }

    public class PinnedAppInfo
    {
        public string Name { get; set; }
        public string Aumid { get; set; }
        public string Hash { get; set; }
        public string TargetPath { get; set; }
        public string ShortcutPath { get; set; }
        public string AutoFile { get; set; }
        public string CustomFile { get; set; }
        public bool HasAuto { get; set; }
        public bool HasCustom { get; set; }
        public bool RecentDisabled { get; set; }
        public int ItemCount { get; set; }
    }

    public class PerAppConfigEntry
    {
        public string Name { get; set; }
        public string Aumid { get; set; }
        public int MaxItems { get; set; }
        public bool RecentEnabled { get; set; }
        public List<string> ExcludedItemKeys { get; set; }

        public PerAppConfigEntry()
        {
            MaxItems = 20;
            RecentEnabled = true;
            ExcludedItemKeys = new List<string>();
        }
    }

    public class AppConfigData
    {
        public int DefaultAppMaxItems { get; set; }
        public string Theme { get; set; }
        public bool? AutoMaintainBackground { get; set; }
        public Dictionary<string, PerAppConfigEntry> Apps { get; set; }
        public List<string> SteamRemovedAppIds { get; set; }
        public List<string> SteamTasks { get; set; }

        public AppConfigData()
        {
            DefaultAppMaxItems = 20;
            Theme = "system";
            AutoMaintainBackground = null;
            Apps = new Dictionary<string, PerAppConfigEntry>(StringComparer.OrdinalIgnoreCase);
            SteamRemovedAppIds = new List<string>();
            SteamTasks = new List<string> { "Store", "Library", "Friends", "BigPicture", "SteamVR", "ExitSteam" };
        }
    }

    public static class JumpListNative
    {
        public const string SteamAppHash = "d356105fac5527ef";
        private static readonly ulong[] crcTable = new ulong[256];

        static JumpListNative()
        {
            ulong poly = 0x92C64265D32139A4UL;
            for (uint i = 0; i < 256; i++)
            {
                ulong crc = i;
                for (int j = 0; j < 8; j++)
                {
                    if ((crc & 1) != 0)
                        crc = (crc >> 1) ^ poly;
                    else
                        crc >>= 1;
                }
                crcTable[i] = crc;
            }
        }

        public static string ComputeAppIdHash(string appId)
        {
            if (string.IsNullOrEmpty(appId)) return "";
            byte[] bytes = Encoding.Unicode.GetBytes(appId.ToUpperInvariant());
            ulong crc = 0xFFFFFFFFFFFFFFFFUL;
            foreach (byte b in bytes)
            {
                crc = (crc >> 8) ^ crcTable[(crc ^ b) & 0xFF];
            }
            return crc.ToString("x16");
        }

        [ComImport, Guid("77f10cf0-3db5-4966-b520-b7c54fd35ed6")]
        private class DestinationList { }

        [ComImport, Guid("2d3468c1-36a7-43b6-ac24-d3f02fd9607a")]
        private class EnumerableObjectCollection { }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("6332debf-87b5-4670-90c0-5e57b408a49e")]
        private interface ICustomDestinationList
        {
            void SetAppID([MarshalAs(UnmanagedType.LPWStr)] string pszAppID);
            void BeginList(out uint pcMinSlots, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
            void AppendCategory([MarshalAs(UnmanagedType.LPWStr)] string pszCategory, [MarshalAs(UnmanagedType.Interface)] object poa);
            void AppendKnownCategory(int category);
            void AddUserTasks([MarshalAs(UnmanagedType.Interface)] object poa);
            void CommitList();
            void GetRemovedDestinations(ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
            void DeleteList([MarshalAs(UnmanagedType.LPWStr)] string pszAppID);
            void AbortList();
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("92ca9dcd-5622-4bba-a805-5e9f541bd8c9")]
        private interface IObjectArray
        {
            void GetCount(out uint pcObjects);
            void GetAt(uint uiIndex, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("5632b1a4-e38a-400a-928a-d4cd63230295")]
        private interface IObjectCollection
        {
            void GetCount(out uint pcObjects);
            void GetAt(uint uiIndex, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
            void AddObject([MarshalAs(UnmanagedType.IUnknown)] object punk);
            void AddFromArray([MarshalAs(UnmanagedType.Interface)] object poaSource);
            void RemoveObjectAt(uint uiIndex);
            void Clear();
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        private interface IPropertyStore
        {
            void GetCount(out uint cProps);
            void GetAt(uint iProp, out PROPERTYKEY pkey);
            void GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
            void SetValue(ref PROPERTYKEY key, ref PROPVARIANT pv);
            void Commit();
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPVARIANT
        {
            public ushort vt;
            public ushort wReserved1;
            public ushort wReserved2;
            public ushort wReserved3;
            public IntPtr pwszVal;
            public IntPtr p2;
        }

        public static string GetLnkAppUserModelId(string lnkPath, out string targetPath)
        {
            targetPath = "";
            var link = new ShellLink();
            try
            {
                ((IPersistFile)link).Load(lnkPath, 0);
                var sl = (IShellLinkW)link;
                var sb = new StringBuilder(1024);
                sl.GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
                targetPath = sb.ToString();

                var ps = (IPropertyStore)link;
                var pkey = new PROPERTYKEY
                {
                    fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
                    pid = 5
                };
                PROPVARIANT pv;
                ps.GetValue(ref pkey, out pv);
                if (pv.vt == 31 && pv.pwszVal != IntPtr.Zero)
                {
                    return Marshal.PtrToStringUni(pv.pwszVal);
                }
                return null;
            }
            catch
            {
                return null;
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }

        private static readonly byte[] LnkSig = new byte[] {
            0x4C,0x00,0x00,0x00,0x01,0x14,0x02,0x00,0x00,0x00,0x00,0x00,0xC0,0x00,0x00,0x00,0x00,0x00,0x00,0x46
        };

        public static List<JumpListItemInfo> ReadItemsFromFile(string filePath, string sourceType, int maxItems)
        {
            var list = new List<JumpListItemInfo>();
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return list;

            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(filePath);
            }
            catch
            {
                return list;
            }

            var offsets = new List<int>();
            int limit = bytes.Length - 20;
            for (int i = 0; i <= limit; i++)
            {
                if (bytes[i] == 0x4C && bytes[i + 1] == 0x00 && bytes[i + 4] == 0x01 && bytes[i + 5] == 0x14)
                {
                    bool match = true;
                    for (int j = 0; j < 20; j++)
                    {
                        if (bytes[i + j] != LnkSig[j]) { match = false; break; }
                    }
                    if (match) offsets.Add(i);
                }
            }

            string tempLnk = Path.Combine(Path.GetTempPath(), "jlc_parse_" + Process.GetCurrentProcess().Id + "_" + Thread.CurrentThread.ManagedThreadId + ".lnk");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                for (int k = 0; k < offsets.Count && list.Count < maxItems; k++)
                {
                    int start = offsets[k];
                    int next = (k + 1 < offsets.Count) ? offsets[k + 1] : bytes.Length;
                    int len = Math.Min(4096, next - start);
                    byte[] slice = new byte[len];
                    Array.Copy(bytes, start, slice, 0, len);
                    try
                    {
                        File.WriteAllBytes(tempLnk, slice);
                        var linkObj = new ShellLink();
                        try
                        {
                            ((IPersistFile)linkObj).Load(tempLnk, 0);
                            var sl = (IShellLinkW)linkObj;
                            var sbPath = new StringBuilder(1024);
                            sl.GetPath(sbPath, sbPath.Capacity, IntPtr.Zero, 0);
                            var sbArgs = new StringBuilder(1024);
                            sl.GetArguments(sbArgs, sbArgs.Capacity);
                            var sbDesc = new StringBuilder(1024);
                            sl.GetDescription(sbDesc, sbDesc.Capacity);
                            var sbIcon = new StringBuilder(1024);
                            int iconIdx;
                            sl.GetIconLocation(sbIcon, sbIcon.Capacity, out iconIdx);

                            string title = null;
                            try
                            {
                                var ps = (IPropertyStore)linkObj;
                                var pkey = new PROPERTYKEY { fmtid = new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9"), pid = 2 };
                                PROPVARIANT pv;
                                ps.GetValue(ref pkey, out pv);
                                if (pv.vt == 31 && pv.pwszVal != IntPtr.Zero)
                                {
                                    title = Marshal.PtrToStringUni(pv.pwszVal);
                                }
                            }
                            catch { }

                            string target = sbPath.ToString();
                            string args = sbArgs.ToString();
                            string desc = sbDesc.ToString();

                            if (string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(desc))
                                title = desc;

                            if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(target) && string.IsNullOrWhiteSpace(args))
                                continue;

                            string display = title;
                            if (string.IsNullOrWhiteSpace(display))
                            {
                                if (!string.IsNullOrWhiteSpace(args)) display = Path.GetFileName(target) + " " + args;
                                else display = target;
                            }

                            var info = new JumpListItemInfo
                            {
                                Title = display,
                                TargetPath = target,
                                Arguments = args,
                                IconPath = sbIcon.ToString(),
                                SourceType = sourceType,
                                FilePath = filePath,
                                Offset = start,
                                Length = len
                            };

                            string key = info.GetUniqueKey();
                            if (seen.Contains(key)) continue;
                            seen.Add(key);

                            list.Add(info);
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(linkObj);
                        }
                    }
                    catch { }
                }
            }
            finally
            {
                try { if (File.Exists(tempLnk)) File.Delete(tempLnk); } catch { }
            }

            return list;
        }

        public static bool RemoveItemAtOffset(string filePath, int offset)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return false;
            FileAttributes attrs = File.GetAttributes(filePath);
            if ((attrs & FileAttributes.ReadOnly) != 0)
            {
                File.SetAttributes(filePath, attrs & ~FileAttributes.ReadOnly);
            }
            byte[] bytes = File.ReadAllBytes(filePath);
            if (offset >= 0 && offset + 20 <= bytes.Length && bytes[offset] == 0x4C)
            {
                for (int i = 0; i < 20; i++) bytes[offset + i] = 0;
                File.WriteAllBytes(filePath, bytes);
                return true;
            }
            return false;
        }

        public static int EnforceAppItemCap(PinnedAppInfo app, int maxItems, IEnumerable<string> excludedKeys)
        {
            int removedCount = 0;
            var excludedSet = excludedKeys != null
                ? new HashSet<string>(excludedKeys, StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var allItems = new List<JumpListItemInfo>();
            if (app.HasCustom)
                allItems.AddRange(ReadItemsFromFile(app.CustomFile, "Custom/Recent", 100));
            if (app.HasAuto)
                allItems.AddRange(ReadItemsFromFile(app.AutoFile, "Auto/Pinned", 100));

            int kept = 0;
            foreach (var item in allItems)
            {
                bool shouldRemove = excludedSet.Contains(item.GetUniqueKey()) || (kept >= maxItems);
                if (shouldRemove)
                {
                    if (RemoveItemAtOffset(item.FilePath, item.Offset))
                        removedCount++;
                }
                else
                {
                    kept++;
                }
            }
            return removedCount;
        }

        public static void DeleteCustomDestinationList(string appId)
        {
            if (string.IsNullOrEmpty(appId)) return;
            var cdl = (ICustomDestinationList)new DestinationList();
            try
            {
                cdl.DeleteList(appId);
            }
            catch { }
            finally
            {
                Marshal.ReleaseComObject(cdl);
            }
        }

        private static IShellLinkW CreateLink(string targetExe, string arguments, string title, string iconPath)
        {
            var link = (IShellLinkW)new ShellLink();
            link.SetPath(targetExe);
            link.SetArguments(arguments);
            if (!string.IsNullOrEmpty(iconPath))
            {
                link.SetIconLocation(iconPath, 0);
            }

            var propStore = (IPropertyStore)link;
            var pkeyTitle = new PROPERTYKEY
            {
                fmtid = new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9"),
                pid = 2
            };
            var pv = new PROPVARIANT
            {
                vt = 31,
                pwszVal = Marshal.StringToCoTaskMemUni(title)
            };
            try
            {
                propStore.SetValue(ref pkeyTitle, ref pv);
                propStore.Commit();
            }
            finally
            {
                Marshal.FreeCoTaskMem(pv.pwszVal);
            }
            return link;
        }

        private static IShellLinkW CreateSeparator()
        {
            var link = (IShellLinkW)new ShellLink();
            var propStore = (IPropertyStore)link;
            var pkeySep = new PROPERTYKEY
            {
                fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
                pid = 6
            };
            var pv = new PROPVARIANT
            {
                vt = 11,
                pwszVal = (IntPtr)(-1)
            };
            propStore.SetValue(ref pkeySep, ref pv);
            propStore.Commit();
            return link;
        }

        public static bool ExpandCustomDestinationHistory(
            string aumid,
            string hash,
            string customFilePath,
            int maxItems,
            IEnumerable<string> excludedKeys,
            string cacheDir
        )
        {
            if (string.IsNullOrEmpty(aumid) || string.IsNullOrEmpty(customFilePath) || !File.Exists(customFilePath))
                return false;

            var currentItems = ReadItemsFromFile(customFilePath, "Custom/Recent", 60);
            if (currentItems.Count == 0) return false;

            if (!Directory.Exists(cacheDir)) Directory.CreateDirectory(cacheDir);
            string historyFile = Path.Combine(cacheDir, hash + ".history.json");
            var ser = new JavaScriptSerializer();

            var cachedItems = new List<JumpListItemInfo>();
            if (File.Exists(historyFile))
            {
                try
                {
                    cachedItems = ser.Deserialize<List<JumpListItemInfo>>(File.ReadAllText(historyFile, Encoding.UTF8)) ?? new List<JumpListItemInfo>();
                }
                catch { }
            }

            var excludedSet = excludedKeys != null
                ? new HashSet<string>(excludedKeys, StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var merged = new List<JumpListItemInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var it in currentItems.Concat(cachedItems))
            {
                if (string.IsNullOrEmpty(it.TargetPath)) continue;
                if (it.Title != null && Regex.IsMatch(it.Title, "^(Exit|Quit|Settings|Preferences|Store|Library|Friends|Big Picture|SteamVR|New tab|New window|New private window)$", RegexOptions.IgnoreCase))
                    continue;

                string key = it.GetUniqueKey();
                if (excludedSet.Contains(key) || seen.Contains(key)) continue;
                seen.Add(key);
                merged.Add(it);
                if (merged.Count >= 50) break;
            }

            try
            {
                File.WriteAllText(historyFile, ser.Serialize(merged), Encoding.UTF8);
            }
            catch { }

            return true;
        }

        public static SteamJumpListResult UpdateSteamJumpList(
            string steamExePath,
            List<SteamGameEntry> candidateGames,
            int maxGamesToAdd,
            IEnumerable<string> customRemovedAppIds,
            IEnumerable<string> enabledTasks
        )
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string steamCustFile = Path.Combine(appData, @"Microsoft\Windows\Recent\CustomDestinations\" + SteamAppHash + ".customDestinations-ms");
            if (File.Exists(steamCustFile))
            {
                try
                {
                    FileAttributes attrs = File.GetAttributes(steamCustFile);
                    if ((attrs & FileAttributes.ReadOnly) != 0)
                        File.SetAttributes(steamCustFile, attrs & ~FileAttributes.ReadOnly);
                }
                catch { }
            }

            var cdl = (ICustomDestinationList)new DestinationList();
            try
            {
                cdl.SetAppID("Valve.Steam.Client");
                Guid iidObjectArray = new Guid("92ca9dcd-5622-4bba-a805-5e9f541bd8c9");
                object removedObj;
                uint minSlots;
                cdl.BeginList(out minSlots, ref iidObjectArray, out removedObj);

                var removedArgs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (customRemovedAppIds != null)
                {
                    foreach (var id in customRemovedAppIds)
                    {
                        removedArgs.Add("steam://launch/" + id + "/Dialog");
                        removedArgs.Add("steam://rungameid/" + id);
                    }
                }

                var removedArr = removedObj as IObjectArray;
                if (removedArr != null)
                {
                    uint remCount = 0;
                    removedArr.GetCount(out remCount);
                    Guid iidShellLink = new Guid("000214F9-0000-0000-C000-000000000046");
                    for (uint i = 0; i < remCount; i++)
                    {
                        try
                        {
                            object itemObj;
                            removedArr.GetAt(i, ref iidShellLink, out itemObj);
                            var sl = itemObj as IShellLinkW;
                            if (sl != null)
                            {
                                var sb = new StringBuilder(1024);
                                sl.GetArguments(sb, sb.Capacity);
                                if (sb.Length > 0) removedArgs.Add(sb.ToString());
                            }
                        }
                        catch { }
                    }
                }

                var recentCol = (IObjectCollection)new EnumerableObjectCollection();
                int added = 0;
                int skipped = 0;
                foreach (var g in candidateGames)
                {
                    string arg = "steam://launch/" + g.AppId + "/Dialog";
                    if (removedArgs.Contains(arg) || removedArgs.Contains("steam://rungameid/" + g.AppId))
                    {
                        skipped++;
                        continue;
                    }
                    var link = CreateLink(steamExePath, arg, g.Name, g.IconPath);
                    recentCol.AddObject(link);
                    added++;
                    if (added >= maxGamesToAdd) break;
                }
                if (added > 0)
                {
                    cdl.AppendCategory("Recent", recentCol);
                }

                if (enabledTasks != null)
                {
                    var taskSet = new HashSet<string>(enabledTasks, StringComparer.OrdinalIgnoreCase);
                    if (taskSet.Count > 0)
                    {
                        var tasksCol = (IObjectCollection)new EnumerableObjectCollection();
                        bool anyTop = false;
                        if (taskSet.Contains("Store")) { tasksCol.AddObject(CreateLink(steamExePath, "steam://store", "Store", steamExePath)); anyTop = true; }
                        if (taskSet.Contains("Library")) { tasksCol.AddObject(CreateLink(steamExePath, "steam://open/games", "Library", steamExePath)); anyTop = true; }
                        if (taskSet.Contains("Friends")) { tasksCol.AddObject(CreateLink(steamExePath, "steam://open/friends", "Friends", steamExePath)); anyTop = true; }

                        bool anyBottom = taskSet.Contains("BigPicture") || taskSet.Contains("SteamVR") || taskSet.Contains("ExitSteam");
                        if (anyTop && anyBottom)
                        {
                            tasksCol.AddObject(CreateSeparator());
                        }
                        if (taskSet.Contains("BigPicture")) tasksCol.AddObject(CreateLink(steamExePath, "steam://open/bigpicture", "Big Picture", steamExePath));
                        if (taskSet.Contains("SteamVR")) tasksCol.AddObject(CreateLink(steamExePath, "steam://startsteamvr", "SteamVR", steamExePath));
                        if (taskSet.Contains("ExitSteam")) tasksCol.AddObject(CreateLink(steamExePath, "-exitsteam", "Exit Steam", steamExePath));

                        cdl.AddUserTasks(tasksCol);
                    }
                }

                cdl.CommitList();
                return new SteamJumpListResult
                {
                    MinSlots = minSlots,
                    AddedCount = added,
                    SkippedRemovedCount = skipped
                };
            }
            finally
            {
                Marshal.ReleaseComObject(cdl);
            }
        }
    }

    public static class JumpListService
    {
        public const string ExplorerAdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        public const string RunStartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string StartupValueName = "JumpListCustomizer";

        public static string GetAppDataDir()
        {
            string appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JumpListCustomizer");
            try
            {
                if (!Directory.Exists(appDataDir)) Directory.CreateDirectory(appDataDir);
            }
            catch { }
            return appDataDir;
        }

        public static string ResolveConfigPath(string exeDir)
        {
            string appDataDir = GetAppDataDir();
            string appDataCfg = Path.Combine(appDataDir, "jump-list-config.json");

            if (!string.IsNullOrEmpty(exeDir))
            {
                try
                {
                    string legacyCfg = Path.Combine(exeDir, "jump-list-config.json");
                    if (File.Exists(legacyCfg) && !string.Equals(Path.GetFullPath(legacyCfg), Path.GetFullPath(appDataCfg), StringComparison.OrdinalIgnoreCase))
                    {
                        if (!File.Exists(appDataCfg))
                        {
                            try { File.Copy(legacyCfg, appDataCfg, true); } catch { }
                        }
                        if (File.Exists(appDataCfg))
                        {
                            try { File.Delete(legacyCfg); } catch { }
                        }
                    }

                    string legacyCache = Path.Combine(exeDir, "cache");
                    string targetCache = Path.Combine(appDataDir, "cache");
                    if (Directory.Exists(legacyCache) && !string.Equals(Path.GetFullPath(legacyCache), Path.GetFullPath(targetCache), StringComparison.OrdinalIgnoreCase))
                    {
                        if (!Directory.Exists(targetCache)) Directory.CreateDirectory(targetCache);
                        if (Directory.Exists(targetCache))
                        {
                            foreach (var f in Directory.GetFiles(legacyCache))
                            {
                                string dest = Path.Combine(targetCache, Path.GetFileName(f));
                                if (!File.Exists(dest))
                                {
                                    try { File.Copy(f, dest, true); } catch { }
                                }
                                if (File.Exists(dest))
                                {
                                    try
                                    {
                                        File.SetAttributes(f, FileAttributes.Normal);
                                        File.Delete(f);
                                    }
                                    catch { }
                                }
                            }
                            try
                            {
                                var di = new DirectoryInfo(legacyCache);
                                di.Attributes &= ~FileAttributes.ReadOnly;
                                Directory.Delete(legacyCache, true);
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }

            return appDataCfg;
        }

        public static string GetCacheDir()
        {
            string cacheDir = Path.Combine(GetAppDataDir(), "cache");
            try
            {
                if (!Directory.Exists(cacheDir)) Directory.CreateDirectory(cacheDir);
            }
            catch { }
            return cacheDir;
        }

        public static AppConfigData LoadAppConfigFromFile(string path)
        {
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    var ser = new JavaScriptSerializer();
                    var data = ser.Deserialize<AppConfigData>(json);
                    if (data != null)
                    {
                        if (data.DefaultAppMaxItems <= 0) data.DefaultAppMaxItems = 20;
                        if (string.IsNullOrEmpty(data.Theme)) data.Theme = "system";
                        if (data.Apps == null) data.Apps = new Dictionary<string, PerAppConfigEntry>(StringComparer.OrdinalIgnoreCase);
                        if (data.SteamRemovedAppIds == null) data.SteamRemovedAppIds = new List<string>();
                        if (data.SteamTasks == null || data.SteamTasks.Count == 0)
                            data.SteamTasks = new List<string> { "Store", "Library", "Friends", "BigPicture", "SteamVR", "ExitSteam" };
                        return data;
                    }
                }
                catch { }
            }
            return new AppConfigData();
        }

        public static void SaveAppConfigToFile(string path, AppConfigData config)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var ser = new JavaScriptSerializer();
                File.WriteAllText(path, ser.Serialize(config), Encoding.UTF8);
            }
            catch { }
        }

        public static bool IsStartupRegistered()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunStartupKey, false))
                {
                    if (key != null)
                    {
                        string val = key.GetValue(StartupValueName) as string;
                        return !string.IsNullOrWhiteSpace(val);
                    }
                }
            }
            catch { }
            return false;
        }

        public static bool IsBackgroundWatcherRunning()
        {
            try
            {
                Mutex existing;
                if (Mutex.TryOpenExisting(@"Local\JumpListCustomizer_BgMutex", out existing))
                {
                    existing.Dispose();
                    return true;
                }
            }
            catch { }
            return false;
        }

        public static void EnsureBackgroundWatcher(bool enable, string targetExePath = null)
        {
            string exePath = string.IsNullOrEmpty(targetExePath) ? Application.ExecutablePath : targetExePath;

            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunStartupKey))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            string cmd = "\"" + exePath + "\" --background";
                            key.SetValue(StartupValueName, cmd, RegistryValueKind.String);
                        }
                        else
                        {
                            key.DeleteValue(StartupValueName, false);
                        }
                    }
                }
            }
            catch { }

            // Stop any existing background instance first so moving/updating the .exe always runs the latest binary & path
            try
            {
                EventWaitHandle stopEvt;
                if (EventWaitHandle.TryOpenExisting(@"Local\JumpListCustomizer_StopSignal", out stopEvt))
                {
                    stopEvt.Set();
                    stopEvt.Dispose();
                    Thread.Sleep(250);
                }
            }
            catch { }

            if (enable)
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = "--background",
                        WorkingDirectory = GetAppDataDir(),
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    Process.Start(psi);
                }
                catch { }
            }
        }

        public static void SignalBackgroundReload()
        {
            try
            {
                EventWaitHandle reloadEvt;
                if (EventWaitHandle.TryOpenExisting(@"Local\JumpListCustomizer_ReloadSignal", out reloadEvt))
                {
                    reloadEvt.Set();
                    reloadEvt.Dispose();
                }
            }
            catch { }
        }

        public static void GetOsJumpListSettings(out int maxItems, out bool isCustomMax, out bool recentEnabled)
        {
            maxItems = 12;
            isCustomMax = false;
            recentEnabled = true;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(ExplorerAdvancedKey, false))
                {
                    if (key != null)
                    {
                        object valMax = key.GetValue("JumpListItems_Maximum");
                        if (valMax != null)
                        {
                            maxItems = Convert.ToInt32(valMax);
                            isCustomMax = true;
                        }
                        object valTrack = key.GetValue("Start_TrackDocs");
                        if (valTrack != null)
                        {
                            recentEnabled = Convert.ToInt32(valTrack) != 0;
                        }
                    }
                }
            }
            catch { }
        }

        public static void SetOsJumpListSettings(int max, bool trackRecent, bool restartExplorer)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(ExplorerAdvancedKey))
            {
                if (key != null)
                {
                    key.SetValue("JumpListItems_Maximum", max, RegistryValueKind.DWord);
                    key.SetValue("Start_JumpListItems", max, RegistryValueKind.DWord);
                    key.SetValue("Start_TrackDocs", trackRecent ? 1 : 0, RegistryValueKind.DWord);
                }
            }

            if (restartExplorer)
            {
                foreach (var p in Process.GetProcessesByName("explorer"))
                {
                    try { p.Kill(); } catch { }
                }
                Thread.Sleep(800);
                if (Process.GetProcessesByName("explorer").Length == 0)
                {
                    Process.Start("explorer.exe");
                }
            }
        }

        private static string ConvertTargetToKnownFolderAumid(string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath)) return "";

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).TrimEnd('\\') + "\\";
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86).TrimEnd('\\') + "\\";
            string sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System).TrimEnd('\\') + "\\";

            if (!string.IsNullOrEmpty(pf86) && targetPath.StartsWith(pf86, StringComparison.OrdinalIgnoreCase))
                return @"{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}\" + targetPath.Substring(pf86.Length);
            if (!string.IsNullOrEmpty(pf) && targetPath.StartsWith(pf, StringComparison.OrdinalIgnoreCase))
                return @"{6D809377-6AF0-444B-8957-A3773F02200E}\" + targetPath.Substring(pf.Length);
            if (!string.IsNullOrEmpty(sys32) && targetPath.StartsWith(sys32, StringComparison.OrdinalIgnoreCase))
                return @"{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\" + targetPath.Substring(sys32.Length);

            return targetPath;
        }

        public static List<PinnedAppInfo> DiscoverPinnedTaskbarApps()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string autoDir = Path.Combine(appData, @"Microsoft\Windows\Recent\AutomaticDestinations");
            string customDir = Path.Combine(appData, @"Microsoft\Windows\Recent\CustomDestinations");
            var appsByHash = new Dictionary<string, PinnedAppInfo>(StringComparer.OrdinalIgnoreCase);
            var orderedList = new List<PinnedAppInfo>();

            Action<string, string, string, string, string> addApp = (name, aumid, target, shortcutPath, explicitHash) =>
            {
                string hash = !string.IsNullOrEmpty(explicitHash) ? explicitHash.ToLowerInvariant() : JumpListNative.ComputeAppIdHash(aumid);
                if (string.IsNullOrWhiteSpace(hash) || appsByHash.ContainsKey(hash)) return;

                string hashTrim = hash.TrimStart('0');
                string autoFile = Path.Combine(autoDir, hash + ".automaticDestinations-ms");
                if (!File.Exists(autoFile) && File.Exists(Path.Combine(autoDir, hashTrim + ".automaticDestinations-ms")))
                    autoFile = Path.Combine(autoDir, hashTrim + ".automaticDestinations-ms");

                string custFile = Path.Combine(customDir, hash + ".customDestinations-ms");
                if (!File.Exists(custFile) && File.Exists(Path.Combine(customDir, hashTrim + ".customDestinations-ms")))
                    custFile = Path.Combine(customDir, hashTrim + ".customDestinations-ms");

                bool isDisabled = false;
                if (File.Exists(autoFile))
                {
                    var fi = new FileInfo(autoFile);
                    if (fi.Length == 0 && (fi.Attributes & FileAttributes.ReadOnly) != 0)
                        isDisabled = true;
                }

                var info = new PinnedAppInfo
                {
                    Name = name,
                    Aumid = aumid,
                    Hash = hash,
                    TargetPath = target,
                    ShortcutPath = shortcutPath,
                    AutoFile = autoFile,
                    CustomFile = custFile,
                    HasAuto = File.Exists(autoFile),
                    HasCustom = File.Exists(custFile),
                    RecentDisabled = isDisabled
                };
                appsByHash[hash] = info;
                orderedList.Add(info);
            };

            // 1. Dynamically parse Taskband\Favorites binary property stores for UWP/MSIX Store apps
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband", false))
                {
                    if (key != null)
                    {
                        byte[] favBytes = key.GetValue("Favorites") as byte[];
                        if (favBytes != null)
                        {
                            var uwpApps = ParseUwpAppsFromTaskbandBytes(favBytes);
                            foreach (var kvp in uwpApps)
                            {
                                addApp(kvp.Value, kvp.Key, "UWP/MSIX App", null, null);
                            }
                        }
                    }
                }
            }
            catch { }

            // 2. Scan User Pinned\ImplicitAppShortcuts
            string impDir = Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\ImplicitAppShortcuts");
            if (Directory.Exists(impDir))
            {
                foreach (var lnk in Directory.GetFiles(impDir, "*.lnk", SearchOption.AllDirectories))
                {
                    string target;
                    string aumid = JumpListNative.GetLnkAppUserModelId(lnk, out target);
                    if (string.IsNullOrEmpty(aumid)) aumid = ConvertTargetToKnownFolderAumid(target);
                    string dirName = new DirectoryInfo(Path.GetDirectoryName(lnk)).Name;
                    addApp(Path.GetFileNameWithoutExtension(lnk), aumid, target, lnk, dirName);
                }
            }

            // 3. Scan User Pinned\TaskBar
            string tbDir = Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
            if (Directory.Exists(tbDir))
            {
                foreach (var lnk in Directory.GetFiles(tbDir, "*.lnk", SearchOption.TopDirectoryOnly))
                {
                    string target;
                    string aumid = JumpListNative.GetLnkAppUserModelId(lnk, out target);
                    if (string.IsNullOrEmpty(aumid)) aumid = ConvertTargetToKnownFolderAumid(target);
                    addApp(Path.GetFileNameWithoutExtension(lnk), aumid, target, lnk, null);
                }
            }

            return orderedList;
        }

        private static Dictionary<string, string> ParseUwpAppsFromTaskbandBytes(byte[] favBytes)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string u16 = Encoding.Unicode.GetString(favBytes);
            var matches = Regex.Matches(u16, @"([A-Za-z0-9_.\-]+_[a-z0-9]{13}![A-Za-z0-9_.\-]+)");
            byte[] dispGuid = new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC").ToByteArray();

            foreach (Match m in matches)
            {
                string aumid = m.Groups[1].Value;
                if (result.ContainsKey(aumid)) continue;

                int bytePos = m.Index * 2;
                string displayName = null;

                int searchEnd = Math.Min(favBytes.Length - 32, bytePos + 1200);
                for (int i = bytePos; i < searchEnd; i++)
                {
                    bool guidMatch = true;
                    for (int j = 0; j < 16; j++)
                    {
                        if (favBytes[i + j] != dispGuid[j]) { guidMatch = false; break; }
                    }
                    if (guidMatch && i + 33 < favBytes.Length)
                    {
                        int vt = BitConverter.ToUInt16(favBytes, i + 25);
                        int charLen = BitConverter.ToInt32(favBytes, i + 29);
                        if (vt == 31 && charLen > 1 && charLen < 100 && i + 33 + (charLen * 2) <= favBytes.Length)
                        {
                            displayName = Encoding.Unicode.GetString(favBytes, i + 33, (charLen - 1) * 2).Trim('\0');
                            break;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(displayName))
                {
                    int bang = aumid.IndexOf('!');
                    string pkg = bang > 0 ? aumid.Substring(0, bang) : aumid;
                    int underscore = pkg.LastIndexOf('_');
                    if (underscore > 0) pkg = pkg.Substring(0, underscore);
                    if (string.Equals(pkg, "Microsoft.WindowsStore", StringComparison.OrdinalIgnoreCase))
                    {
                        displayName = "Microsoft Store";
                    }
                    else
                    {
                        string[] parts = pkg.Split('.');
                        displayName = parts.Length > 1 ? parts[parts.Length - 1] : pkg;
                    }
                }

                result[aumid] = displayName;
            }
            return result;
        }

        public static List<JumpListItemInfo> GetAppJumpListItems(PinnedAppInfo app, int max = 40)
        {
            var items = new List<JumpListItemInfo>();
            if (app.HasCustom)
                items.AddRange(JumpListNative.ReadItemsFromFile(app.CustomFile, "Custom/Recent", max));
            if (app.HasAuto)
                items.AddRange(JumpListNative.ReadItemsFromFile(app.AutoFile, "Auto/Pinned", max));
            return items;
        }

        public static string GetSteamInstallDir()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam", false))
                {
                    if (key != null)
                    {
                        string p = key.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(p))
                        {
                            p = p.Replace('/', '\\');
                            if (Directory.Exists(p)) return p;
                        }
                    }
                }
            }
            catch { }

            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam", false))
                {
                    if (key != null)
                    {
                        string p = key.GetValue("InstallPath") as string;
                        if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) return p;
                    }
                }
            }
            catch { }

            string defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            return Directory.Exists(defaultPath) ? defaultPath : null;
        }

        public static List<SteamGameEntry> GetSteamRecentGames(int limit = 45)
        {
            string steamDir = GetSteamInstallDir();
            if (string.IsNullOrEmpty(steamDir) || !Directory.Exists(steamDir)) return new List<SteamGameEntry>();

            var iconMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string[] shortcutDirs = new[]
            {
                Path.Combine(appData, @"Microsoft\Windows\Start Menu\Programs\Steam"),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            };

            foreach (var dir in shortcutDirs)
            {
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    foreach (var urlFile in Directory.GetFiles(dir, "*.url"))
                    {
                        try
                        {
                            string txt = File.ReadAllText(urlFile);
                            var mId = Regex.Match(txt, @"URL=steam://rungameid/(\d+)");
                            if (mId.Success)
                            {
                                string id = mId.Groups[1].Value;
                                var mIco = Regex.Match(txt, @"IconFile=(.+)");
                                if (mIco.Success)
                                {
                                    string ico = mIco.Groups[1].Value.Trim();
                                    if (File.Exists(ico)) iconMap[id] = ico;
                                }
                            }
                        }
                        catch { }
                    }
                }
            }

            var libs = new List<string> { steamDir };
            string libVdf = Path.Combine(steamDir, @"steamapps\libraryfolders.vdf");
            if (File.Exists(libVdf))
            {
                foreach (var line in File.ReadAllLines(libVdf))
                {
                    var m = Regex.Match(line, "\"path\"\\s+\"([^\"]+)\"");
                    if (m.Success)
                    {
                        string p = m.Groups[1].Value.Replace(@"\\", @"\");
                        if (Directory.Exists(p) && !libs.Contains(p, StringComparer.OrdinalIgnoreCase))
                            libs.Add(p);
                    }
                }
            }

            var installedMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var lib in libs)
            {
                string appsDir = Path.Combine(lib, "steamapps");
                if (Directory.Exists(appsDir))
                {
                    foreach (var acf in Directory.GetFiles(appsDir, "appmanifest_*.acf"))
                    {
                        try
                        {
                            string txt = File.ReadAllText(acf, Encoding.UTF8);
                            var mId = Regex.Match(txt, "\"appid\"\\s+\"(\\d+)\"");
                            var mName = Regex.Match(txt, "\"name\"\\s+\"([^\"]+)\"");
                            if (mId.Success && mName.Success)
                            {
                                string name = mName.Groups[1].Value;
                                if (!Regex.IsMatch(name, "Steamworks Common Redistributables|Proton|Steam Linux Runtime", RegexOptions.IgnoreCase))
                                {
                                    installedMap[mId.Groups[1].Value] = name;
                                }
                            }
                        }
                        catch { }
                    }
                }
            }

            string userdataDir = Path.Combine(steamDir, "userdata");
            if (!Directory.Exists(userdataDir)) return new List<SteamGameEntry>();

            var localConfigs = Directory.GetFiles(userdataDir, "localconfig.vdf", SearchOption.AllDirectories)
                .Select(f => new FileInfo(f))
                .OrderByDescending(fi => fi.LastWriteTimeUtc)
                .ToList();
            if (localConfigs.Count == 0) return new List<SteamGameEntry>();

            string content = File.ReadAllText(localConfigs[0].FullName, Encoding.UTF8);
            var matches = Regex.Matches(content, "\"(\\d+)\"\\s*\\{\\s*(?:[^{}]|\\{[^{}]*\\})*?\"LastPlayed\"\\s*\"(\\d+)\"");

            string steamExe = Path.Combine(steamDir, "steam.exe");
            var entries = new List<SteamGameEntry>();
            foreach (Match m in matches)
            {
                string appId = m.Groups[1].Value;
                long lastPlayed;
                if (long.TryParse(m.Groups[2].Value, out lastPlayed) && lastPlayed > 0 && installedMap.ContainsKey(appId))
                {
                    entries.Add(new SteamGameEntry
                    {
                        AppId = appId,
                        Name = installedMap[appId],
                        IconPath = iconMap.ContainsKey(appId) ? iconMap[appId] : steamExe,
                        LastPlayed = lastPlayed
                    });
                }
            }

            return entries.OrderByDescending(e => e.LastPlayed).Take(limit).ToList();
        }

        public static int GetPlayniteQuickLaunchLimit()
        {
            string pnCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Playnite\config.json");
            if (File.Exists(pnCfg))
            {
                try
                {
                    string raw = File.ReadAllText(pnCfg, Encoding.UTF8);
                    var m = Regex.Match(raw, "\"QuickLaunchItems\"\\s*:\\s*(\\d+)");
                    if (m.Success) return int.Parse(m.Groups[1].Value);
                }
                catch { }
            }
            return 10;
        }

        public static void SetPlayniteQuickLaunchLimit(int limit)
        {
            string pnCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Playnite\config.json");
            if (File.Exists(pnCfg))
            {
                string raw = File.ReadAllText(pnCfg, Encoding.UTF8);
                if (Regex.IsMatch(raw, "\"QuickLaunchItems\"\\s*:\\s*\\d+"))
                {
                    string updated = Regex.Replace(raw, "\"QuickLaunchItems\"\\s*:\\s*\\d+", "\"QuickLaunchItems\": " + limit);
                    File.WriteAllText(pnCfg, updated, Encoding.UTF8);
                }
            }
        }
    }

    public static class BackgroundWatcher
    {
        private static DateTime lastSelfWriteUtc = DateTime.MinValue;
        private static readonly object syncLock = new object();
        private static System.Threading.Timer debounceTimer;
        private static string cfgPath;
        private static string cacheDir;

        public static void Run()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\JumpListCustomizer_BgMutex", out createdNew))
            {
                if (!createdNew) return;

                var stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\JumpListCustomizer_StopSignal");
                var reloadEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\JumpListCustomizer_ReloadSignal");

                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                cfgPath = JumpListService.ResolveConfigPath(exeDir);
                cacheDir = JumpListService.GetCacheDir();

                debounceTimer = new System.Threading.Timer(_ => PerformUniversalSync(), null, Timeout.Infinite, Timeout.Infinite);
                PerformUniversalSync();

                var watchers = new List<FileSystemWatcher>();
                try
                {
                    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

                    string autoDir = Path.Combine(appData, @"Microsoft\Windows\Recent\AutomaticDestinations");
                    if (Directory.Exists(autoDir))
                    {
                        var fswAuto = new FileSystemWatcher(autoDir, "*.automaticDestinations-ms")
                        {
                            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime
                        };
                        FileSystemEventHandler onAutoChange = (s, e) => OnExternalChange();
                        RenamedEventHandler onAutoRename = (s, e) => OnExternalChange();
                        fswAuto.Changed += onAutoChange;
                        fswAuto.Created += onAutoChange;
                        fswAuto.Renamed += onAutoRename;
                        fswAuto.EnableRaisingEvents = true;
                        watchers.Add(fswAuto);
                    }

                    string custDir = Path.Combine(appData, @"Microsoft\Windows\Recent\CustomDestinations");
                    if (Directory.Exists(custDir))
                    {
                        var fswCust = new FileSystemWatcher(custDir, "*.customDestinations-ms")
                        {
                            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime
                        };
                        FileSystemEventHandler onCustChange = (s, e) => OnExternalChange();
                        RenamedEventHandler onCustRename = (s, e) => OnExternalChange();
                        fswCust.Changed += onCustChange;
                        fswCust.Created += onCustChange;
                        fswCust.Renamed += onCustRename;
                        fswCust.EnableRaisingEvents = true;
                        watchers.Add(fswCust);
                    }

                    string steamDir = JumpListService.GetSteamInstallDir();
                    if (!string.IsNullOrEmpty(steamDir))
                    {
                        string userdataDir = Path.Combine(steamDir, "userdata");
                        if (Directory.Exists(userdataDir))
                        {
                            var fswVdf = new FileSystemWatcher(userdataDir, "localconfig.vdf")
                            {
                                IncludeSubdirectories = true,
                                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
                            };
                            FileSystemEventHandler onVdfChange = (s, e) => OnExternalChange();
                            RenamedEventHandler onVdfRename = (s, e) => OnExternalChange();
                            fswVdf.Changed += onVdfChange;
                            fswVdf.Created += onVdfChange;
                            fswVdf.Renamed += onVdfRename;
                            fswVdf.EnableRaisingEvents = true;
                            watchers.Add(fswVdf);
                        }
                    }

                    WaitHandle[] handles = new WaitHandle[] { stopEvent, reloadEvent };
                    while (true)
                    {
                        int signaled = WaitHandle.WaitAny(handles);
                        if (signaled == 0) break;
                        if (signaled == 1) PerformUniversalSync();
                    }
                }
                finally
                {
                    foreach (var w in watchers)
                    {
                        try { w.EnableRaisingEvents = false; w.Dispose(); } catch { }
                    }
                    stopEvent.Dispose();
                    reloadEvent.Dispose();
                }
            }
        }

        private static void OnExternalChange()
        {
            if ((DateTime.UtcNow - lastSelfWriteUtc).TotalSeconds < 3.0)
                return;
            try
            {
                debounceTimer.Change(750, Timeout.Infinite);
            }
            catch { }
        }

        private static void PerformUniversalSync()
        {
            lock (syncLock)
            {
                if ((DateTime.UtcNow - lastSelfWriteUtc).TotalSeconds < 1.5)
                    return;

                try
                {
                    var cfg = JumpListService.LoadAppConfigFromFile(cfgPath);
                    var pinnedApps = JumpListService.DiscoverPinnedTaskbarApps();

                    int maxConfigured = cfg.DefaultAppMaxItems > 0 ? cfg.DefaultAppMaxItems : 25;
                    if (cfg.Apps != null)
                    {
                        foreach (var kvp in cfg.Apps)
                        {
                            if (kvp.Value.RecentEnabled && kvp.Value.MaxItems + 3 > maxConfigured)
                                maxConfigured = kvp.Value.MaxItems + 3;
                        }
                    }

                    int curOsMax;
                    bool isCustom;
                    bool curOsRecent;
                    JumpListService.GetOsJumpListSettings(out curOsMax, out isCustom, out curOsRecent);
                    if (!curOsRecent || curOsMax < maxConfigured)
                    {
                        JumpListService.SetOsJumpListSettings(Math.Max(curOsMax, maxConfigured), true, false);
                    }

                    lastSelfWriteUtc = DateTime.UtcNow;

                    foreach (var app in pinnedApps)
                    {
                        int appMax = cfg.DefaultAppMaxItems > 0 ? cfg.DefaultAppMaxItems : 20;
                        bool appEnabled = !app.RecentDisabled;
                        List<string> excludedKeys = null;

                        if (cfg.Apps != null && cfg.Apps.ContainsKey(app.Hash))
                        {
                            var entry = cfg.Apps[app.Hash];
                            appMax = entry.MaxItems;
                            appEnabled = entry.RecentEnabled;
                            excludedKeys = entry.ExcludedItemKeys;
                        }

                        if (!appEnabled || appMax <= 0)
                        {
                            if (File.Exists(app.AutoFile))
                            {
                                var fi = new FileInfo(app.AutoFile);
                                if (fi.Length > 0 || (fi.Attributes & FileAttributes.ReadOnly) == 0)
                                {
                                    File.SetAttributes(app.AutoFile, fi.Attributes & ~FileAttributes.ReadOnly);
                                    File.WriteAllBytes(app.AutoFile, new byte[0]);
                                    File.SetAttributes(app.AutoFile, FileAttributes.ReadOnly);
                                }
                            }
                            continue;
                        }

                        if (string.Equals(app.Hash, JumpListNative.SteamAppHash, StringComparison.OrdinalIgnoreCase))
                        {
                            string steamDir = JumpListService.GetSteamInstallDir();
                            if (!string.IsNullOrEmpty(steamDir))
                            {
                                string steamExe = Path.Combine(steamDir, "steam.exe");
                                if (File.Exists(steamExe))
                                {
                                    var candidates = JumpListService.GetSteamRecentGames(appMax + 25);
                                    if (candidates.Count > 0)
                                    {
                                        JumpListNative.UpdateSteamJumpList(steamExe, candidates, appMax + 2, cfg.SteamRemovedAppIds, cfg.SteamTasks);
                                    }
                                }
                            }
                            continue;
                        }

                        if (app.HasCustom)
                        {
                            JumpListNative.ExpandCustomDestinationHistory(app.Aumid, app.Hash, app.CustomFile, appMax, excludedKeys, cacheDir);
                        }
                        JumpListNative.EnforceAppItemCap(app, appMax, excludedKeys);
                    }

                    lastSelfWriteUtc = DateTime.UtcNow;
                }
                catch { }
            }
        }
    }
}
