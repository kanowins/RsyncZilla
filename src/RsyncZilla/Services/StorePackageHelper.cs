using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace RsyncZilla.Services
{
    /// <summary>
    /// Detects whether RsyncZilla is running as a Microsoft Store / MSIX packaged application.
    /// </summary>
    public static class StorePackageHelper
    {
        private const int APPMODEL_ERROR_NO_PACKAGE = 15700;
        private const int ERROR_INSUFFICIENT_BUFFER = 122;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
        private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder? packageFullName);

        private static readonly Lazy<bool> _isMsix = new(DetectMsix);

        public static bool IsRunningAsMsix() => _isMsix.Value;

        private static bool DetectMsix()
        {
            try
            {
                int length = 0;
                int result = GetCurrentPackageFullName(ref length, null);
                return result == ERROR_INSUFFICIENT_BUFFER || (result == 0 && length > 0);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Returns the stable App Execution Alias path for RsyncAskPass.exe when installed via MSIX/Microsoft Store,
        /// so external AI MCP clients do not break when the Store updates the package version folder.
        /// </summary>
        public static string GetMsixMcpAliasPath()
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, "Microsoft", "WindowsApps", "RsyncAskPass.exe");
        }
    }
}
