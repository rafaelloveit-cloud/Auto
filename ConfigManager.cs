using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoBot
{
    public class ConfigManager
    {
        private static readonly string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoBot", "config.json");

        private static readonly string InstancesPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoBot", "instances");

        public GlobalConfig Global { get; set; } = new();
        public Dictionary<int, InstanceConfig> Instances { get; set; } = new();

        [JsonIgnore]
        private static ConfigManager? _instance;
        
        [JsonIgnore]
        public static ConfigManager Instance => _instance ??= Load();

        public static ConfigManager Load()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
                Directory.CreateDirectory(InstancesPath);

                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    return JsonSerializer.Deserialize<ConfigManager>(json) ?? new();
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText("error.log", $"[{DateTime.Now}] Erro ao carregar config: {ex.Message}\n");
            }
            
            return new ConfigManager();
        }

        public void Save()
        {
            try
            {
                var options = new JsonSerializerOptions 
                { 
                    WriteIndented = true,
                    Converters = { new JsonStringEnumConverter() }
                };
                
                string json = JsonSerializer.Serialize(this, options);
                File.WriteAllText(ConfigPath, json);
            }
            catch (Exception ex)
            {
                File.AppendAllText("error.log", $"[{DateTime.Now}] Erro ao salvar config: {ex.Message}\n");
            }
        }

        public void SaveInstance(BotInstance instance)
        {
            try
            {
                string path = Path.Combine(InstancesPath, $"instance_{instance.Pid}.json");
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(instance.Config, options);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                File.AppendAllText("error.log", $"[{DateTime.Now}] Erro ao salvar instância {instance.Pid}: {ex.Message}\n");
            }
        }

        public InstanceConfig? LoadInstance(int pid)
        {
            try
            {
                string path = Path.Combine(InstancesPath, $"instance_{pid}.json");
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    return JsonSerializer.Deserialize<InstanceConfig>(json);
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText("error.log", $"[{DateTime.Now}] Erro ao carregar instância {pid}: {ex.Message}\n");
            }
            return null;
        }
    }

    public class GlobalConfig
    {
        public bool AutoConnectEnabled { get; set; } = false;
        public bool StartMinimized { get; set; } = false;
        public bool ShowBalloonTips { get; set; } = true;
        public HotkeyConfig Hotkeys { get; set; } = new();
        public MemoryConfig Memory { get; set; } = new();
        public UIConfig UI { get; set; } = new();
    }

    public class HotkeyConfig
    {
        public string ToggleVisibility { get; set; } = "Insert";
        public string ToggleTools { get; set; } = "Control+Insert";
        public string EmergencyStop { get; set; } = "Pause";
    }

    public class MemoryConfig
    {
        public IntPtr HPAddress { get; set; }
        public IntPtr MaxHPAddress { get; set; }
        public IntPtr MPAddress { get; set; }
        public IntPtr MaxMPAddress { get; set; }
        public IntPtr RESAddress { get; set; }
        public IntPtr MaxRESAddress { get; set; }
        public IntPtr CharNameAddress { get; set; }
        public IntPtr ClassAddress { get; set; }
        public IntPtr PlayerXAddress { get; set; }
        public IntPtr PlayerYAddress { get; set; }
        
        public MemValueType HPType { get; set; } = MemValueType.Float;
        public MemValueType MaxHPType { get; set; } = MemValueType.Int2;
        public MemValueType MPType { get; set; } = MemValueType.Float;
        public MemValueType MaxMPType { get; set; } = MemValueType.Int2;
        public MemValueType RESType { get; set; } = MemValueType.Float;
        public MemValueType MaxRESType { get; set; } = MemValueType.Int2;
        public MemValueType ClassType { get; set; } = MemValueType.Int4;
    }

    public class UIConfig
    {
        public float Opacity { get; set; } = 0.85f;
        public bool TopMost { get; set; } = true;
        public bool ShowTimer { get; set; } = true;
        public bool ShowCharName { get; set; } = true;
        public string AccentColor { get; set; } = "#1C64D2";
        public int Width { get; set; } = 320;
    }
}