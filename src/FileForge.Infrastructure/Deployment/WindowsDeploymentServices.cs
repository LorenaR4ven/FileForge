using System.Diagnostics;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace FileForge.Infrastructure.Deployment;

[SupportedOSPlatform("windows")]
public sealed class WindowsUserRegistryStore : IUserRegistryStore
{
    private static void Check(string path){if(!ExplorerRegistration.Keys.Contains(path,StringComparer.OrdinalIgnoreCase))throw new IOException("Only FileForge's three exclusive HKCU keys are supported.");}
    public RegistryNode? Read(string key)
    {
        Check(key);using var root=RegistryKey.OpenBaseKey(RegistryHive.CurrentUser,RegistryView.Registry64);using var node=root.OpenSubKey(key,false);return node is null?null:ReadNode(node,0);
    }
    private static RegistryNode ReadNode(RegistryKey key,int depth)
    {
        if(depth>2 || key.ValueCount>32 || key.SubKeyCount>8)throw new IOException("Unexpected Registry subtree; no modifications allowed.");
        var values=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
        foreach(var name in key.GetValueNames()){var kind=key.GetValueKind(name);if(kind is not (RegistryValueKind.String or RegistryValueKind.DWord))throw new IOException("Unexpected Registry value type.");values[name]=key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames)!;}
        var children=new Dictionary<string,RegistryNode>(StringComparer.OrdinalIgnoreCase);
        foreach(var name in key.GetSubKeyNames()){using var child=key.OpenSubKey(name)!;children[name]=ReadNode(child,depth+1);}
        return new(values,children);
    }
    public void Write(string key,RegistryNode node)
    {
        Check(key);using var root=RegistryKey.OpenBaseKey(RegistryHive.CurrentUser,RegistryView.Registry64);using var current=root.CreateSubKey(key,true);WriteNode(current,node);
    }
    private static void WriteNode(RegistryKey key,RegistryNode node)
    {
        // Write replaces the validated owned node. The old backend only merged, leaving obsolete verb settings behind on upgrade.
        var current=key.GetValueNames().ToDictionary(x=>x,x=>key.GetValue(x)!,StringComparer.OrdinalIgnoreCase);
        foreach(var obsolete in ExplorerRegistration.ObsoleteValues(current,node))key.DeleteValue(obsolete,false);
        foreach(var value in node.Values)key.SetValue(value.Key,value.Value,value.Value is int?RegistryValueKind.DWord:RegistryValueKind.String);
        foreach(var child in node.Children){using var nested=key.CreateSubKey(child.Key,true);WriteNode(nested,child.Value);}
    }
    public void Delete(string key){Check(key);using var root=RegistryKey.OpenBaseKey(RegistryHive.CurrentUser,RegistryView.Registry64);root.DeleteSubKeyTree(key,false);}
}
public sealed class InstalledProcessProbe : IInstalledProcessProbe
{
    public bool IsRunning(string executable)
    {
        foreach(var process in Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(executable)))
        {
            using(process){try{if(process.MainModule?.FileName is { } path && InstallationPaths.Same(path,executable))return true;}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}}
        }
        return false;
    }
}