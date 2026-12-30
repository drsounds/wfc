using System.Text.Json;

namespace DrSounds.WFC
{
    /// <summary>Saves the preferences of aspects, and which plugins are disabled, in the user's profile.</summary>
    internal sealed class WFCPreferenceStore(WFCApp app)
    {
        private sealed class State
        {
            public List<string> DisabledPlugins { get; set; } = new();
            public Dictionary<string, Dictionary<string, string>> Values { get; set; } = new();
        }

        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private State? state;
        private string? statePath;

        // The application can set ProfileDirectory in InitInstance.
        private string FilePath => Path.Combine(app.ProfileDirectory, "Preferences.json");

        private State Current
        {
            get
            {
                if (state is null || statePath != FilePath)
                    state = Read(statePath = FilePath);
                return state;
            }
        }

        public bool IsPluginEnabled(string id) => !Current.DisabledPlugins.Contains(id);

        public void SetPluginEnabled(string id, bool enabled)
        {
            if (IsPluginEnabled(id) == enabled)
                return;
            Change(state =>
            {
                state.DisabledPlugins.Remove(id);
                if (!enabled)
                    state.DisabledPlugins.Add(id);
            });
        }

        public string? GetValue(string aspectId, string key) =>
            Current.Values.GetValueOrDefault(aspectId)?.GetValueOrDefault(key);

        public void SetValue(string aspectId, string key, string value) => Change(state =>
        {
            if (!state.Values.TryGetValue(aspectId, out Dictionary<string, string>? values))
                state.Values.Add(aspectId, values = new());
            values[key] = value;
        });

        /// <summary>Changes the file as it is now, because another instance of the application may have written it.</summary>
        private void Change(Action<State> change)
        {
            string path = FilePath;
            State next = Read(path);
            change(next);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            string temporaryPath = $"{path}.{Environment.ProcessId}.tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(next, JsonOptions));
            File.Move(temporaryPath, path, true);
            state = next;
            statePath = path;
        }

        /// <summary>Reads the file. Like the layout of toolbars, an unreadable one cannot stop the application.</summary>
        private static State Read(string path)
        {
            try
            {
                if (File.Exists(path) && JsonSerializer.Deserialize<State>(File.ReadAllText(path)) is
                    { DisabledPlugins: not null, Values: not null } state && state.Values.Values.All(values => values is not null))
                    return state;
            }
            catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
            {
                System.Diagnostics.Trace.TraceWarning($"The preferences could not be read: {exception.Message}");
            }
            return new State();
        }
    }
}
