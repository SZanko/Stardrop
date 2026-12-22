using System.Text.Json;

namespace Stardrop.Tests.Infrastructure
{
    /// <summary>
    /// Mirror of the production JsonSerializerOptions used for persisted files. Drift risk: production creates these
    /// options inline at every call site. Phase 5 replaces those sites with stores, and these tests are then rewired
    /// to the stores. Until then, a change to a production option must be copied here by hand.
    /// </summary>
    internal static class PersistedJson
    {
        // Read: new JsonSerializerOptions { AllowTrailingCommas = true } at Program.cs:109,
        // MainWindowViewModel.cs:192/272/653, MainWindow.axaml.cs:113/350/902/2438/3139.
        // Case-sensitive, comments rejected.
        public static readonly JsonSerializerOptions Read = new JsonSerializerOptions { AllowTrailingCommas = true };

        // Write: new JsonSerializerOptions() { WriteIndented = true } at SettingsWindow.axaml.cs:539,
        // MainWindow.axaml.cs:345/1565 (Settings) and MainWindowViewModel.cs:210/290/815,
        // MainWindow.axaml.cs:363/922/3373 (ClientData).
        public static readonly JsonSerializerOptions Write = new JsonSerializerOptions { WriteIndented = true };

        // Collection: CollectionCache.cs:15 (WriteIndented = true, PropertyNameCaseInsensitive = true). Used by plan 02-06.
        public static readonly JsonSerializerOptions Collection = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
    }
}
