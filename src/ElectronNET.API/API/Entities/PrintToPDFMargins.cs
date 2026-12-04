namespace ElectronNET.API.Entities
{
    /// <summary>
    /// Margins for Electron's webContents.printToPDF API. Values are measured in inches.
    /// Unlike <see cref="Margins"/>, this structure has no marginType field.
    /// </summary>
    public class PrintToPDFMargins
    {
        public double? Top { get; set; }
        public double? Bottom { get; set; }
        public double? Left { get; set; }
        public double? Right { get; set; }

        /// <summary>Converts legacy shared margins to PDF margins.</summary>
        public static implicit operator PrintToPDFMargins(Margins margins)
        {
            if (margins == null) return null;
            return new PrintToPDFMargins
            {
                Top = margins.Top,
                Bottom = margins.Bottom,
                Left = margins.Left,
                Right = margins.Right
            };
        }

        /// <summary>Converts PDF margins to the legacy shared margin structure.</summary>
        public static implicit operator Margins(PrintToPDFMargins margins)
        {
            if (margins == null) return null;
            return new Margins
            {
                Top = margins.Top ?? 0,
                Bottom = margins.Bottom ?? 0,
                Left = margins.Left ?? 0,
                Right = margins.Right ?? 0
            };
        }
    }
}
