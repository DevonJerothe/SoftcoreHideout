using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;
using SoftcoreHideoutServer;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using System.Text.Json;

namespace SoftcoreHideoutServer
{
    public record ModMetaData : IModMetadata
    {
        public string ModGuid { get; init; } = "com.earwaxking.softcorehideout";
        public string Name { get; init; } = "SoftcoreHideout";
        public string Author { get; init; } = "Earwaxking";
        public List<string>? Contributors { get; init; }
        public Version Version { get; init; } = new("2.0.0");
        public Range SptVersion { get; init; } = new("~5.0.0");
        public bool HasPrepatcher { get; init; } = false;
        public List<string>? Incompatibilities { get; init; }
        public Dictionary<string, Range>? ModDependencies { get; init; }
        public string? Url { get; init; }
        public string License { get; init; } = "MIT";
    }
    
    public class HideoutConfig
    {
        public List<HideoutModule> Modules { get; set; } = [];
    }
    
    public class HideoutModule
    {
        public int AreaType { get; set; }
        public string AreaName { get; set; } = string.Empty;
        public List<HideoutModuleStage> Stages { get; set; } = [];
    }

    public class HideoutModuleStage
    {
        public int Stage { get; set; }
        public List<string> ItemTpls { get; set; } = [];
    }
}

[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public class SoftcoreHideout(HideoutTable hideoutTable, ISptLogger<SoftcoreHideout> logger) : IOnLoad
{
    private readonly Dictionary<(int Area, int Stage), HashSet<string>> _stageLookup = new();

    private void BuildStageLookup(List<HideoutModule> modules)
    {
        foreach (var hideoutModule in modules)
        {
            if (hideoutModule.Stages.Count == 0) continue;
            
            foreach (var stage in hideoutModule.Stages)
            {
                var key = (hideoutModule.AreaType, stage.Stage);
                if (!_stageLookup.TryGetValue(key, out var value))
                {
                    _stageLookup[key] = [];
                }

                foreach (var requirement in stage.ItemTpls)
                {
                    _stageLookup[key].Add(requirement);
                }
            }
        }
    }

    private void PatchHideout(List<HideoutArea> hideoutAreas)
    {
        try
        {
            foreach (var area in hideoutAreas)
            {
                if (area.Stages is null) continue;
                var areaType = (int)area.Type;
                foreach (var (level, stage) in area.Stages)
                {
                    if (!int.TryParse(level, out var levelKey)) continue;
                    var lookupKey = (areaType, levelKey);
                    if (!_stageLookup.TryGetValue(lookupKey, out var itemTpls))
                    {
                        continue;
                    }
                    
                    if (stage.Requirements is null) continue;
                    foreach (var item in stage.Requirements.Where(item => itemTpls.Contains(item.TemplateId)))
                    {
                        item.IsSpawnedInSession = false;
                    }
                }
            }
            
            logger.Success("[SoftcoreHideoutServer] All Hideout requirements updated!");
        }
        catch(Exception e)
        {
            logger.Error("[SoftcoreHideoutServer] Failed to patch hideout area:  " + e.Message);
        }
    }
    
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        // String configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "user/mods/SoftcoreHideout/Config", "HideoutStages.json");
        string modPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        string configPath = Path.Combine(modPath, "Config", "HideoutStages.json");
        if (!File.Exists(configPath))
        {
            logger.Error("[SoftcoreHideoutServer] Config file not found at: " + configPath);
            return Task.CompletedTask;
        }

        try
        {
            var configContent = File.ReadAllText(configPath);

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };
            
            var config = JsonSerializer.Deserialize<HideoutConfig>(configContent, jsonOptions);
            
            if (config is { Modules.Count: > 0 })
            {
                BuildStageLookup(config.Modules);
                logger.Success("[SoftcoreHideoutServer] Loaded HideoutModule Data! - Patching FIR requirements now...");
            }
            else
            {
                logger.Info("[SoftcoreHideoutServer] No HideoutModule data found in config. Skipping...");
                return  Task.CompletedTask;
            }
            
            // patch FIR items
            PatchHideout(hideoutTable.Areas);
        }
        catch(Exception e)
        {
            logger.Error("[SoftcoreHideoutServer] Failed to patch: " + e.Message);
        }
        
        return Task.CompletedTask;
    }
}