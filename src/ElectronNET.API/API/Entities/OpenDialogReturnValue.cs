namespace ElectronNET.API.Entities
{
    /// <summary>Full result from Electron's dialog.showOpenDialog API.</summary>
    public class OpenDialogReturnValue
    {
        public bool Canceled { get; set; }
        public string[] FilePaths { get; set; }
        public string[] Bookmarks { get; set; }
    }
}
