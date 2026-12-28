using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Esvazia as miniaturas guardadas pelo mesmo limpador da Limpeza de Disco. O Windows refaz as que precisar.</summary>
    static class ThumbnailCache
    {
        const string Key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches\Thumbnail Cache";

        public static bool Clear()
        {
            using (var key = Registry.LocalMachine.OpenSubKey(Key))
            {
                Guid id;
                if (key == null || !Guid.TryParse(Convert.ToString(key.GetValue("")), out id))
                    return false;
                object cleaner = null;
                try
                {
                    cleaner = Activator.CreateInstance(Type.GetTypeFromCLSID(id, true));
                    var cache = (IEmptyVolumeCache)cleaner;
                    IntPtr name,
                        description;
                    int flags = 0;
                    string volume = Environment.GetFolderPath(Environment.SpecialFolder.Windows).Substring(0, 3);
                    if (cache.Initialize(key.Handle.DangerousGetHandle(), volume, out name, out description, ref flags) != 0)
                        return false;
                    var progress = new Progress();
                    long used;
                    cache.GetSpaceUsed(out used, progress);
                    int hr = cache.Purge(used, progress);
                    cache.Deactivate(out flags);
                    return hr >= 0;
                }
                catch (COMException)
                {
                    return false;
                }
                catch (InvalidCastException)
                {
                    return false;
                }
                finally
                {
                    if (cleaner != null)
                        Marshal.ReleaseComObject(cleaner);
                }
            }
        }

        sealed class Progress : IEmptyVolumeCacheCallBack
        {
            public int ScanProgress(long used, int flags, IntPtr status)
            {
                return 0;
            }

            public int PurgeProgress(long freed, long left, int flags, IntPtr status)
            {
                return 0;
            }
        }

        [ComImport, Guid("8FCE5227-04DA-11D1-A004-00805F8ABE06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEmptyVolumeCache
        {
            [PreserveSig]
            int Initialize(
                IntPtr key,
                [MarshalAs(UnmanagedType.LPWStr)] string volume,
                out IntPtr name,
                out IntPtr description,
                ref int flags
            );

            [PreserveSig]
            int GetSpaceUsed(out long used, IEmptyVolumeCacheCallBack callback);

            [PreserveSig]
            int Purge(long amount, IEmptyVolumeCacheCallBack callback);

            [PreserveSig]
            int ShowProperties(IntPtr window);

            [PreserveSig]
            int Deactivate(out int flags);
        }

        [ComImport, Guid("6E793361-73C6-11D0-8469-00AA00442901"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEmptyVolumeCacheCallBack
        {
            [PreserveSig]
            int ScanProgress(long used, int flags, [MarshalAs(UnmanagedType.SysInt)] IntPtr status);

            [PreserveSig]
            int PurgeProgress(long freed, long left, int flags, [MarshalAs(UnmanagedType.SysInt)] IntPtr status);
        }
    }
}
