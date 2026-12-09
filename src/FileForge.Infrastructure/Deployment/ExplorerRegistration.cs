namespace FileForge.Infrastructure.Deployment;

public sealed record RegistryNode(IReadOnlyDictionary<string, object> Values, IReadOnlyDictionary<string, RegistryNode> Children);
public interface IUserRegistryStore
{
    RegistryNode? Read(string key);
    void Write(string key, RegistryNode node);
    void Delete(string key);
}
public static class ExplorerRegistration
{
    public const string SelectedFolderKey = @"Software\Classes\Directory\shell\FileForge";
    public const string BackgroundKey = @"Software\Classes\Directory\Background\shell\FileForge";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge";
    public static readonly string[] Keys = [SelectedFolderKey, BackgroundKey, UninstallKey];
    public static string Command(string executable, bool background)
    {
        var full=InstallationPaths.Full(executable);
        if(!System.IO.Path.GetFileName(full).Equals(ProductIdentity.Executable,StringComparison.OrdinalIgnoreCase)) throw new IOException("Integration must target the installed FileForge executable.");
        // Append \. so even a drive-root ending in \ cannot escape its closing argument quote.
        return "\""+full+"\" --source \""+(background?"%V":"%1")+"\\.\"";
    }
    public static RegistryNode Context(string target,bool background)
    {
        var executable=System.IO.Path.Combine(target,ProductIdentity.Executable);
        var values=new Dictionary<string,object> { [""]="Search with FileForge",["Icon"]="\""+executable+"\",0",["FileForgeOwner"]=ProductIdentity.Id,["FileForgeLocation"]=target };
        // MultiSelectModel describes selected-item verbs, not the background (no selection).
        if(!background)values["MultiSelectModel"]="Single";
        return new(values,
            new Dictionary<string,RegistryNode> { ["command"]=new(new Dictionary<string,object> { [""]=Command(executable,background) },new Dictionary<string,RegistryNode>()) });
    }
    internal static IReadOnlyList<string> ObsoleteValues(IReadOnlyDictionary<string,object> current,RegistryNode next)
    {
        var obsolete=current.Keys.Where(x=>!next.Values.ContainsKey(x)).ToArray();
        if(obsolete.Any(x=>x!="MultiSelectModel"||current[x] is not string value||value!="Single"))throw new IOException("Unexpected obsolete Registry value retained; no replacement allowed.");
        return obsolete;
    }
    public static RegistryNode Application(InstalledState state)
    {
        long bytes=0;foreach(var file in state.Files){if(File.Exists(file.Path)) bytes+=new FileInfo(file.Path).Length;}
        return new(new Dictionary<string,object> { ["DisplayName"]="FileForge",["DisplayVersion"]=state.Version,["InstallLocation"]=state.Location,["DisplayIcon"]="\""+System.IO.Path.Combine(state.Location,ProductIdentity.Executable)+"\",0",["UninstallString"]="\""+System.IO.Path.Combine(state.Location,"Uninstall.exe")+"\"",["NoModify"]=1,["NoRepair"]=1,["ExplorerIntegration"]=state.Options.Explorer?1:0,["StartMenuShortcut"]=state.Options.StartMenu?1:0,["DesktopShortcut"]=state.Options.Desktop?1:0,["EstimatedSize"]=(int)Math.Min(int.MaxValue,(bytes+1023)/1024),["FileForgeOwner"]=ProductIdentity.Id,["FileForgeLocation"]=state.Location },new Dictionary<string,RegistryNode>());
    }
}
public sealed class UserInstallationRegistry(IUserRegistryStore store) : IInstallationRegistry
{
    private sealed record Snapshot(string Target,IReadOnlyDictionary<string,RegistryNode?> Nodes);
    public ExistingInstallation? Find()
    {
        var node=store.Read(ExplorerRegistration.UninstallKey);if(node is null)return null;
        if(Value(node,"FileForgeOwner")!=ProductIdentity.Id)throw new IOException("An unrelated application owns the FileForge uninstall key; no changes allowed.");
        var location=InstallationPaths.Full(Value(node,"InstallLocation")??throw new IOException("Registered location is missing."));
        var version=Value(node,"DisplayVersion");if(!Version.TryParse(version,out _))throw new IOException("Registered version is invalid.");
        return new(version!,location);
    }
    public object Capture(string target)
    {
        var nodes=new Dictionary<string,RegistryNode?>();
        foreach(var key in ExplorerRegistration.Keys){var node=store.Read(key);Validate(key,node,target);nodes[key]=node;}
        return new Snapshot(target,nodes);
    }
    public void Apply(InstalledState state)
    {
        foreach(var key in ExplorerRegistration.Keys)Validate(key,store.Read(key),state.Location);
        if(state.Options.Explorer){store.Write(ExplorerRegistration.SelectedFolderKey,ExplorerRegistration.Context(state.Location,false));store.Write(ExplorerRegistration.BackgroundKey,ExplorerRegistration.Context(state.Location,true));}
        else {store.Delete(ExplorerRegistration.SelectedFolderKey);store.Delete(ExplorerRegistration.BackgroundKey);}
        store.Write(ExplorerRegistration.UninstallKey,ExplorerRegistration.Application(state));
    }
    public void Remove(InstalledState state)
    {
        foreach(var key in ExplorerRegistration.Keys)Validate(key,store.Read(key),state.Location);
        foreach(var key in ExplorerRegistration.Keys)store.Delete(key);
    }
    public void Restore(object snapshot)
    {
        var saved=(Snapshot)snapshot;
        foreach(var key in ExplorerRegistration.Keys){Validate(key,store.Read(key),saved.Target);if(saved.Nodes[key] is { } node)store.Write(key,node);else store.Delete(key);}
    }
    private static string? Value(RegistryNode node,string key)=>node.Values.TryGetValue(key,out var value)?value as string:null;
    private static void Validate(string key,RegistryNode? node,string target)
    {
        if(node is null)return;
        if(Value(node,"FileForgeOwner")!=ProductIdentity.Id || !InstallationPaths.Same(Value(node,"FileForgeLocation")??"",target))throw new IOException("Unowned or different-location Registry entry retained: "+key);
        var expected=key==ExplorerRegistration.UninstallKey
            ?new HashSet<string>(["DisplayName","DisplayVersion","InstallLocation","DisplayIcon","UninstallString","NoModify","NoRepair","ExplorerIntegration","StartMenuShortcut","DesktopShortcut","EstimatedSize","FileForgeOwner","FileForgeLocation"],StringComparer.OrdinalIgnoreCase)
            :new HashSet<string>(["","Icon","MultiSelectModel","FileForgeOwner","FileForgeLocation"],StringComparer.OrdinalIgnoreCase);
        if(node.Values.Keys.Any(x=>!expected.Contains(x)) || node.Children.Keys.Any(x=>key==ExplorerRegistration.UninstallKey || !x.Equals("command",StringComparison.OrdinalIgnoreCase)))throw new IOException("Unexpected Registry values/subkeys retained: "+key);
        foreach(var child in node.Children.Values)if(child.Children.Count>0 || child.Values.Keys.Any(x=>x!=""))throw new IOException("Unrecognized command subkey retained.");
    }
}