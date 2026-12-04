using System;

namespace ElectronNET.API.Entities
{
    /// <summary>Metadata for a crash report stored by Electron.</summary>
    public class CrashReport
    {
        public DateTime Date { get; set; }
        public string Id { get; set; }
    }
}
