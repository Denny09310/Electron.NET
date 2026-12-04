using System.Collections.Generic;

namespace ElectronNET.API.Entities
{
    /// <summary>Options used to initialize Electron's main-process crash reporter.</summary>
    public class CrashReporterOptions
    {
        /// <summary>URL that receives crash report POST requests. Required unless UploadToServer is false.</summary>
        public string SubmitURL { get; set; }

        /// <summary>Product name included in crash reports. Defaults to the Electron app name.</summary>
        public string ProductName { get; set; }

        /// <summary>Deprecated alias for the global _companyName annotation.</summary>
        [System.Obsolete("Use GlobalExtra[\"_companyName\"] instead.")]
        public string CompanyName { get; set; }

        /// <summary>Whether crash reports should be uploaded. Null leaves Electron's default unchanged.</summary>
        public bool? UploadToServer { get; set; }

        /// <summary>Whether the operating system crash handler should be suppressed for main-process crashes.</summary>
        public bool? IgnoreSystemCrashHandler { get; set; }

        /// <summary>Extra annotations for crashes in the main process.</summary>
        public Dictionary<string, string> Extra { get; set; }

        /// <summary>Extra annotations shared by all processes monitored by Crashpad.</summary>
        public Dictionary<string, string> GlobalExtra { get; set; }

        /// <summary>Whether crash reports should be gzip-compressed. Electron defaults this to true.</summary>
        public bool? Compress { get; set; }

        /// <summary>Whether uploads are rate-limited to one per hour.</summary>
        public bool? RateLimit { get; set; }
    }
}
