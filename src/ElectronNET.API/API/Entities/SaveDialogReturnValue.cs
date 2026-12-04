namespace ElectronNET.API.Entities
{
    /// <summary>Full result from Electron's dialog.showSaveDialog API.</summary>
    public class SaveDialogReturnValue
    {
        public bool Canceled { get; set; }
        public string FilePath { get; set; }
        public string Bookmark { get; set; }
    }
}
