using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BIOSMenuStudio.Core;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class MenuCatalog
{
    public string Schema { get; set; } = "";
    public bool Virtual { get; set; }
    public string VirtualNotice { get; set; } = "";
    public ToolInfo Tool { get; set; } = new();
    public string GeneratedUtc { get; set; } = "";
    public double ElapsedSeconds { get; set; }
    public CatalogInputInfo Input { get; set; } = new();
    public CatalogFirmwareInfo Firmware { get; set; } = new();
    public int ModulesScanned { get; set; }
    public List<HiiModuleInfo> HiiModules { get; set; } = new();
    public VisibilityTableInfo VisibilityTable { get; set; } = new();
    public List<FormSetInfo> FormSets { get; set; } = new();
    public List<OtherFormSetInfo> OtherFormSets { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public string OutputDirectory { get; set; } = "";
    public string CatalogPath { get; set; } = "";
    public string PathIndexPath { get; set; } = "";
}

public sealed class ToolInfo { public string Name { get; set; } = ""; public string Version { get; set; } = ""; public string Mode { get; set; } = ""; }
public sealed class CatalogInputInfo { public string Name { get; set; } = ""; public string Path { get; set; } = ""; public long Size { get; set; } public string Sha256 { get; set; } = ""; }
public sealed class CatalogFirmwareInfo
{
    public string Id { get; set; } = ""; public string Sha256 { get; set; } = ""; public string SourceName { get; set; } = "";
    public string Family { get; set; } = ""; public string Confidence { get; set; } = "";
    public int FirmwareVolumes { get; set; } public int PeModules { get; set; }
}
public sealed class HiiModuleInfo
{
    public string Name { get; set; } = ""; public string File { get; set; } = ""; public string Sha256 { get; set; } = "";
    public string Language { get; set; } = ""; public List<int> FormPackages { get; set; } = new(); public int FormSets { get; set; } public int Forms { get; set; }
}
public sealed class VisibilityTableInfo { public string Module { get; set; } = ""; public bool Available { get; set; } public List<VisibilityRecordInfo> Records { get; set; } = new(); }
public sealed class VisibilityRecordInfo { public string Guid { get; set; } = ""; public int Flag { get; set; } public JsonElement? FileOffset { get; set; } public JsonElement? Rva { get; set; } public int Order { get; set; } }
public sealed class OtherFormSetInfo { public string Guid { get; set; } = ""; public string Title { get; set; } = ""; public string ModuleName { get; set; } = ""; }

public sealed class FormSetInfo
{
    public string Guid { get; set; } = "";
    public string Title { get; set; } = "";
    public string Help { get; set; } = "";
    public List<FormInfo> Forms { get; set; } = new();
    public List<VarStoreInfo> VarStores { get; set; } = new();
    public string RootFormId { get; set; } = "";
    public FormSetStats Stats { get; set; } = new();
    public string ModuleName { get; set; } = "";
    public string ModuleFile { get; set; } = "";
    public string ModuleSha256 { get; set; } = "";
    public string IfrTextPath { get; set; } = "";
    public int IfrFormPackage { get; set; }
    public int IfrStringPackage { get; set; }
    public string IfrLanguage { get; set; } = "";
    public string Role { get; set; } = "";
    public bool VisibilityKnown { get; set; }
    public bool VisibleByDefault { get; set; }
    public bool HiddenByFirmwareTable { get; set; }
    public int? BrowserFlag { get; set; }
    public int? BrowserOrder { get; set; }
    public string FirmwareId { get; set; } = "";

    [JsonIgnore] public bool IsHidden => HiddenByFirmwareTable;
    [JsonIgnore] public string TabTitle => Title == "EXIT" ? "Exit" : (string.IsNullOrWhiteSpace(Title) ? "未命名 FormSet" : Title);
    [JsonIgnore] public string VisibilityLabel => HiddenByFirmwareTable ? "固件表隐藏" : VisibilityKnown ? "默认可见" : "可见性未知";
    [JsonIgnore] public string VisibilityTone => HiddenByFirmwareTable ? "amber" : VisibilityKnown ? "green" : "gray";
    [JsonIgnore] public string CountsLine => $"{Stats.Forms} 个 Form · {Stats.Questions} 个问题项 · {Stats.Options} 个选项";
    [JsonIgnore] public FormInfo? RootForm => Forms.FirstOrDefault(f => f.FormId == RootFormId) ?? Forms.FirstOrDefault();
}

public sealed class VarStoreInfo { public string Guid { get; set; } = ""; public string Id { get; set; } = ""; public long? Size { get; set; } public string Name { get; set; } = ""; public bool Efi { get; set; } }
public sealed class FormSetStats
{
    public int Forms { get; set; } public int ReachableForms { get; set; } public int Questions { get; set; } public int Options { get; set; }
    public int ConditionalItems { get; set; } public int Submenus { get; set; } public Dictionary<string, int> ItemsByKind { get; set; } = new();
}

public sealed class FormInfo
{
    public string FormId { get; set; } = "";
    public string Title { get; set; } = "";
    public int SourceLine { get; set; }
    public List<MenuItemInfo> Items { get; set; } = new();
    public int Index { get; set; }
    public List<string> PathFormIds { get; set; } = new();
    public List<string> PathTitles { get; set; } = new();
    public bool Reachable { get; set; }
    public int SubmenuCount { get; set; }
    public int QuestionCount { get; set; }
    public int VisibleItemCount { get; set; }
    [JsonIgnore] public string PathText => string.Join(" › ", PathTitles);
    [JsonIgnore] public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? "（无标题表单）" : Title;
    [JsonIgnore] public int SubmenuItems => Items.Count(i => i.Kind == "Ref");
}

public sealed class ConditionInfo
{
    public string Kind { get; set; } = "";
    public List<string> Expression { get; set; } = new();
    [JsonIgnore] public string ExpressionText => string.Join(" ", Expression);
    [JsonIgnore] public string LocalizedKind => Kind switch
    {
        "SuppressIf" => "条件隐藏", "GrayOutIf" => "条件置灰", "DisableIf" => "条件禁用",
        "InconsistentIf" => "不一致时标记", "NoSubmitIf" => "满足时不提交", "WarningIf" => "条件警告", _ => Kind
    };
}

public sealed class OptionInfo
{
    public string Label { get; set; } = "";
    public decimal? Value { get; set; }
    public bool IsDefault { get; set; }
    public bool IsManufacturingDefault { get; set; }
    public List<ConditionInfo> Conditions { get; set; } = new();
    [JsonIgnore] public string ValueText
    {
        get
        {
            if (!Value.HasValue) return "—";
            var v = Value.Value;
            return v >= 0 && v <= ulong.MaxValue ? $"{v:0} (0x{(ulong)v:X})" : $"{v:0}";
        }
    }
    [JsonIgnore] public bool IsConditional => Conditions.Count > 0;
}

public sealed class MenuItemInfo : ObservableObject
{
    private string _simulatedLabel = "";
    public string Kind { get; set; } = "";
    public string Prompt { get; set; } = "";
    public string Help { get; set; } = "";
    public int SourceLine { get; set; }
    public List<ConditionInfo> Conditions { get; set; } = new();
    public string? QuestionId { get; set; }
    public string? QuestionFlags { get; set; }
    public string? VarStoreId { get; set; }
    public string? VarOffset { get; set; }
    public string? VarStoreInfo { get; set; }
    public string? Flags { get; set; }
    public int? Size { get; set; }
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }
    public decimal? Step { get; set; }
    public int? MinSize { get; set; }
    public int? MaxSize { get; set; }
    public string? QuestionConfig { get; set; }
    public string? TargetFormId { get; set; }
    public string? TargetTitle { get; set; }
    public bool TargetFound { get; set; }
    public List<OptionInfo> Options { get; set; } = new();
    public decimal? DefaultValue { get; set; }
    public string? DefaultLabel { get; set; }
    public bool? CheckboxDefault { get; set; }
    public bool? CheckboxMfgDefault { get; set; }
    public bool IsInteractiveQuestion { get; set; }
    public int OptionCount { get; set; }
    public string Text { get; set; } = "";

    [JsonIgnore] public string RuntimeKey { get; set; } = "";
    [JsonIgnore] public int RuntimeIndex { get; set; }
    [JsonIgnore] public string SimulatedLabel { get => _simulatedLabel; set { if (Set(ref _simulatedLabel, value)) { OnPropertyChanged(nameof(DisplayValue)); OnPropertyChanged(nameof(IsSimulated)); OnPropertyChanged(nameof(DisplayTone)); } } }
    [JsonIgnore] public bool IsSimulated => !string.IsNullOrEmpty(SimulatedLabel);
    [JsonIgnore] public string DisplayTone => IsSimulated ? "violet" : "green";
    [JsonIgnore] public string PromptDisplay => string.IsNullOrWhiteSpace(Prompt) ? (Kind == "Subtitle" ? "" : "（未命名字段）") : Prompt;
    [JsonIgnore] public bool IsSubtitle => Kind == "Subtitle";
    [JsonIgnore] public bool IsRef => Kind == "Ref";
    [JsonIgnore] public bool IsText => Kind == "Text";
    [JsonIgnore] public bool IsAction => Kind == "Action";
    [JsonIgnore] public bool IsPassword => Kind == "Password";
    [JsonIgnore] public bool IsTitleVisible => Kind != "Subtitle";
    [JsonIgnore] public string PromptTone => IsSubtitle ? "cyan" : IsConditionDimmed ? "dim" : "primary";
    [JsonIgnore] public string KindLabel => Kind switch
    {
        "Ref" => "子菜单", "OneOf" => "单选", "CheckBox" => "开关", "Numeric" => "数值", "Action" => "操作",
        "Text" => "只读", "Password" => "密码", "String" => "文本", "Date" => "日期", "Time" => "时间",
        "OrderedList" => "有序列表", "ResetButton" => "重置", "Subtitle" => "分节", _ => Kind
    };
    [JsonIgnore] public string KindTone => Kind switch
    {
        "Ref" => "blue", "OneOf" => "violet", "CheckBox" => "green", "Numeric" => "blue", "Action" => "amber",
        "Password" => "red", "String" => "violet", "Date" or "Time" => "blue", _ => "gray"
    };
    [JsonIgnore] public bool ShowKindPill => Kind is not ("Subtitle" or "Text" or "Ref");
    [JsonIgnore] public string DefaultDisplay
    {
        get
        {
            if (Kind == "Ref") return TargetFound ? "进入 ›" : "目标未找到";
            if (Kind == "Text") return string.IsNullOrEmpty(Text) ? "（空）" : Text;
            if (Kind == "Action") return "执行 ›";
            if (Kind == "Password") return "••••••••";
            if (Kind == "Date" || Kind == "Time") return "固件运行时值";
            if (!string.IsNullOrWhiteSpace(DefaultLabel)) return DefaultLabel!;
            return "—";
        }
    }
    [JsonIgnore] public string DisplayValue => IsSimulated ? SimulatedLabel : DefaultDisplay;
    [JsonIgnore] public string ValueCaption => IsSimulated ? "模拟值" : Kind switch
    {
        "OneOf" or "CheckBox" or "Numeric" => "固件默认", "Text" => "只读信息", "Action" => "操作", "Ref" => "目标 Form",
        "Date" or "Time" => "动态值", _ => ""
    };
    [JsonIgnore] public string RangeText
    {
        get
        {
            if (Kind == "Numeric" && Min.HasValue && Max.HasValue) return $"{Min.Value} – {Max.Value} · 步长 {Step ?? 0}";
            if (Kind is "OneOf" or "OrderedList") return $"{Options.Count} 个选项";
            if (Kind == "CheckBox") return "Disabled / Enabled";
            if (Kind is "String") return $"{MinSize ?? 0}–{MaxSize ?? 0} 字节";
            return "";
        }
    }
    [JsonIgnore] public string RefTargetDisplay => Kind == "Ref" ? (TargetFound ? $"{TargetTitle}  ·  FormId {TargetFormId}" : $"未找到 FormId {TargetFormId}") : "";
    [JsonIgnore] public bool HasConditions => Conditions.Count > 0;
    [JsonIgnore] public bool IsSuppressed => Conditions.Any(c => c.Kind == "SuppressIf");
    [JsonIgnore] public bool IsGrayed => Conditions.Any(c => c.Kind == "GrayOutIf");
    [JsonIgnore] public bool IsDisabled => Conditions.Any(c => c.Kind == "DisableIf");
    [JsonIgnore] public bool IsConditionDimmed => Conditions.Count > 0;
    [JsonIgnore] public string ConditionBadge
    {
        get
        {
            var kinds = Conditions.Select(c => c.LocalizedKind).Distinct().ToArray();
            return kinds.Length == 0 ? "" : string.Join(" · ", kinds);
        }
    }
    [JsonIgnore] public string ConditionTone => IsSuppressed ? "amber" : IsDisabled ? "red" : "gray";
    [JsonIgnore] public string ConditionDetail => string.Join("\n", Conditions.Select(c => $"{c.Kind}: {c.ExpressionText}"));
    [JsonIgnore] public string VarStoreLine
    {
        get
        {
            if (IsRef || IsSubtitle) return "";
            if (Kind == "Text") return "IFR 只读显示字段";
            if (Kind == "Action") return $"QuestionId {QuestionId} · Action callback config";
            return $"VarStoreId {VarStoreId ?? "—"} · VarOffset {VarOffset ?? VarStoreInfo ?? "—"} · Size {Size?.ToString() ?? "—"} bits · Flags {Flags ?? "—"}";
        }
    }
}

public sealed class CatalogSummary
{
    public string Family { get; set; } = "";
    public string FirmwareId { get; set; } = "";
    public int FirmwareVolumes { get; set; }
    public int PeModules { get; set; }
    public int ModulesScanned { get; set; }
    public int HiiModuleCount { get; set; }
    public int FormSetCount { get; set; }
    public int VisibleFormSetCount { get; set; }
    public int HiddenFormSetCount { get; set; }
    public int FormCount { get; set; }
    public int ReachableFormCount { get; set; }
    public int QuestionCount { get; set; }
    public int OptionCount { get; set; }
    public int SubmenuCount { get; set; }
    public int ConditionalCount { get; set; }
    public int WarningCount { get; set; }
    public int OtherFormSetCount { get; set; }
    public double ElapsedSeconds { get; set; }
}
