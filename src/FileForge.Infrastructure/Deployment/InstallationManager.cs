using System.Text.Json;

namespace FileForge.Infrastructure.Deployment;

/// <summary>Explicit installer operations only. Never called by search or ordinary desktop startup.</summary>
public sealed class InstallationManager(IInstallationRegistry registry, IInstalledProcessProbe processes, InstallationEnvironment environment)
{
    private static readonly SemaphoreSlim Gate = new(1,1);
    private sealed record Change(string Path, string? OldHash, string? Backup, string? NewHash);
    public string ValidateTarget(string path)
    {
        var target=InstallationPaths.Full(path); InstallationPaths.CheckAncestors(target);
        if(InstallationPaths.Same(target,System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetPathRoot(target)!))) throw new IOException("A drive/share root cannot be the installation directory.");
        foreach(var root in environment.ProtectedRoots.Where(x=>!string.IsNullOrWhiteSpace(x)).Select(InstallationPaths.Full))
            if(InstallationPaths.Within(root,target)) throw new IOException("Choose a dedicated application subdirectory, not a profile, Documents, Desktop or Start Menu root/ancestor.");
        foreach(var tree in environment.ForbiddenTrees.Where(x=>!string.IsNullOrWhiteSpace(x)).Select(InstallationPaths.Full))
            if(InstallationPaths.Within(target,tree) || InstallationPaths.Within(tree,target)) throw new IOException("Per-user installation cannot target a protected system directory.");
        return target;
    }
    public InstalledState? ReadInstalled(string path)
    {
        var target=ValidateTarget(path); var marker=System.IO.Path.Combine(target,ProductIdentity.ManifestName);
        if(!File.Exists(marker)) return null;
        var state=JsonSerializer.Deserialize<InstalledState>(File.ReadAllText(marker),ProductIdentity.Json) ?? throw new IOException("Invalid installation ownership manifest.");
        if(state.ProductId!=ProductIdentity.Id || !InstallationPaths.Same(InstallationPaths.Full(state.Location),target) || !Version.TryParse(state.Version,out _)) throw new IOException("Unrecognized installation ownership/version.");
        if(state.Files.Select(x=>x.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=state.Files.Count) throw new IOException("Duplicate ownership entries.");
        foreach(var file in state.Files) { ValidateOwnedPath(file.Path,target); ValidateHash(file.Sha256); }
        foreach(var directory in state.CreatedDirectories) ValidateCreatedDirectory(directory,target);
        return state;
    }
    public SetupResult Install(InstallRequest request)
    {
        if(!Gate.Wait(0)) throw new IOException("Another setup operation is active.");
        try { return InstallCore(request); } finally { Gate.Release(); }
    }
    private SetupResult InstallCore(InstallRequest request)
    {
        var target=ValidateTarget(request.Target); var payload=InstallationPaths.Full(request.Payload);
        if(InstallationPaths.Within(payload,target) || InstallationPaths.Within(target,payload)) throw new IOException("Installer payload and installation directory must be separate.");
        var package=JsonSerializer.Deserialize<PayloadManifest>(File.ReadAllText(System.IO.Path.Combine(payload,ProductIdentity.PayloadName)),ProductIdentity.Json) ?? throw new IOException("Missing package manifest.");
        if(package.ProductId!=ProductIdentity.Id || !Version.TryParse(package.Version,out var incoming) || package.Files.Count==0) throw new IOException("Invalid package identity/version.");
        if(!package.Files.Any(x=>x.Path==ProductIdentity.Executable)) throw new IOException("Package has no FileForge executable.");
        var old=ReadInstalled(target); var known=registry.Find();
        if(known is not null && !InstallationPaths.Same(InstallationPaths.Full(known.Location),target)) throw new IOException("FileForge is already installed at "+known.Location+". Upgrade that location or uninstall it first.");
        if(known is not null && old is null) throw new IOException("Registered installation ownership manifest is missing; automatic overwrite is not allowed.");
        if(old is not null && Version.Parse(old.Version)>incoming) throw new IOException("Downgrades are not supported. Existing installation was not changed.");
        if(processes.IsRunning(System.IO.Path.Combine(target,ProductIdentity.Executable))) throw new ApplicationRunningException();
        var oldFiles=old?.Files.ToDictionary(x=>x.Path,StringComparer.OrdinalIgnoreCase) ?? new(StringComparer.OrdinalIgnoreCase);
        var desired=new List<(string Source,string Target,string Hash)>();
        foreach(var file in package.Files)
        {
            ValidateHash(file.Sha256); var source=InstallationPaths.Child(payload,file.Path); InstallationPaths.CheckAncestors(source, false);
            if(InstallationPaths.Hash(source)!=file.Sha256.ToUpperInvariant()) throw new IOException("Package hash mismatch: "+file.Path);
            if(file.Path.Equals(ProductIdentity.ManifestName,StringComparison.OrdinalIgnoreCase) || file.Path.Equals("Uninstall.exe",StringComparison.OrdinalIgnoreCase)) throw new IOException("Reserved package manifest name.");
            desired.Add((source,InstallationPaths.Child(target,file.Path),file.Sha256.ToUpperInvariant()));
        }
        AddExtra(request.Uninstaller,System.IO.Path.Combine(target,"Uninstall.exe"));
        if(request.Options.StartMenu) AddExtra(request.StartShortcut,environment.StartShortcut);
        if(request.Options.Desktop) AddExtra(request.DesktopShortcut,environment.DesktopShortcut);
        if(desired.Select(x=>x.Target).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=desired.Count) throw new IOException("Colliding package/shortcut destinations.");
        foreach(var file in desired)
        {
            ValidateOwnedPath(file.Target,target); InstallationPaths.CheckAncestors(file.Target);
            if(Directory.Exists(file.Target)) throw new IOException("File/directory collision: "+file.Target);
            if(File.Exists(file.Target) && (!oldFiles.TryGetValue(file.Target,out var owned) || InstallationPaths.Hash(file.Target)!=owned.Sha256)) throw new IOException("Unowned or modified file would be overwritten; installation stopped: "+file.Target);
        }
        var integrationSnapshot=registry.Capture(target); var changes=new List<Change>(); var created=new HashSet<string>(old?.CreatedDirectories ?? [],StringComparer.OrdinalIgnoreCase);
        var backups=new List<string>(); var temporaryFiles=new List<string>(); var warnings=new List<string>();
        var marker=System.IO.Path.Combine(target,ProductIdentity.ManifestName); var oldMarker=File.Exists(marker)?File.ReadAllBytes(marker):null;
        var backupRoot=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"FileForge-setup-backup-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(backupRoot);
        try
        {
            foreach(var file in desired)
            {
                var prior=File.Exists(file.Target)?InstallationPaths.Hash(file.Target):null;
                if (prior is not null && (!oldFiles.TryGetValue(file.Target,out var previous) || previous.Sha256!=prior)) throw new IOException("A destination became unowned/modified during setup: "+file.Target);
                var backup=Backup(file.Target,prior);
                EnsureDirectory(System.IO.Path.GetDirectoryName(file.Target)!);
                AtomicCopy(file.Source,file.Target,prior,temporaryFiles,file.Hash);
                changes.Add(new(file.Target,prior,backup,file.Hash));
            }
            var desiredNames=desired.Select(x=>x.Target).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var retained=new List<OwnedFile>();
            foreach(var file in oldFiles.Values.Where(x=>!desiredNames.Contains(x.Path)))
            {
                ValidateOwnedPath(file.Path,target); InstallationPaths.CheckAncestors(file.Path);
                if(!File.Exists(file.Path)) continue;
                if(InstallationPaths.Hash(file.Path)!=file.Sha256) { warnings.Add("Modified obsolete/disabled resource retained: "+file.Path); retained.Add(file); continue; }
                var backup=Backup(file.Path,file.Sha256); File.Delete(file.Path); changes.Add(new(file.Path,file.Sha256,backup,null));
            }
            var state=new InstalledState(ProductIdentity.Id,package.Version,target,request.Options,
                desired.Select(x=>new OwnedFile(x.Target,x.Hash)).Concat(retained).ToArray(),created.ToArray());
            registry.Apply(state);
            WriteMarker(state,marker,temporaryFiles);
            return new(true,warnings.AsReadOnly());
        }
        catch(Exception failure)
        {
            var rollbackErrors=new List<string>();
            try { registry.Restore(integrationSnapshot); } catch(Exception ex) { rollbackErrors.Add("Registry rollback: "+ex.Message); }
            foreach(var change in changes.AsEnumerable().Reverse())
            {
                try
                {
                    InstallationPaths.CheckAncestors(change.Path);
                    var current=File.Exists(change.Path)?InstallationPaths.Hash(change.Path):null;
                    if(current!=change.NewHash) { rollbackErrors.Add("Externally changed file retained during rollback: "+change.Path); continue; }
                    if(change.Backup is not null) AtomicCopy(change.Backup,change.Path,current,temporaryFiles,change.OldHash!);
                    else if(File.Exists(change.Path)) File.Delete(change.Path);
                }
                catch(Exception ex) { rollbackErrors.Add(ex.Message); }
            }
            try
            {
                if(oldMarker is not null) File.WriteAllBytes(marker,oldMarker);
                else if(File.Exists(marker)) File.Delete(marker);
            }
            catch(Exception ex) { rollbackErrors.Add("Ownership rollback: "+ex.Message); }
            RemoveEmpty(created.Except(old?.CreatedDirectories ?? [],StringComparer.OrdinalIgnoreCase),target);
            throw new IOException("Installation failed; rollback was attempted. "+failure.Message+(rollbackErrors.Count>0?" Incomplete rollback: "+string.Join(" | ",rollbackErrors):" Previous owned resources restored."),failure);
        }
        finally
        {
            foreach(var file in temporaryFiles.Concat(backups)) { try { if(File.Exists(file)) File.Delete(file); } catch(IOException) { } catch(UnauthorizedAccessException) { } }
            if(Directory.Exists(backupRoot) && !Directory.EnumerateFileSystemEntries(backupRoot).Any()) Directory.Delete(backupRoot);
        }
        void AddExtra(string source,string destination)
        {
            source=InstallationPaths.Full(source); InstallationPaths.CheckAncestors(source, false);
            desired.Add((source,InstallationPaths.Full(destination),InstallationPaths.Hash(source)));
        }
        string? Backup(string path,string? hash)
        {
            if(hash is null) return null;
            var backup=System.IO.Path.Combine(backupRoot,Guid.NewGuid().ToString("N")); File.Copy(path,backup,false); backups.Add(backup); if(InstallationPaths.Hash(backup)!=hash) throw new IOException("Owned file changed during backup: "+path); return backup;
        }
        void EnsureDirectory(string path)
        {
            var missing=new Stack<string>();
            for(string? dir=path;dir is not null && !Directory.Exists(dir);dir=System.IO.Path.GetDirectoryName(dir)) { InstallationPaths.CheckAncestors(dir); missing.Push(dir); }
            while(missing.Count>0) { var dir=missing.Pop(); Directory.CreateDirectory(dir); if(!environment.ProtectedRoots.Concat(environment.ForbiddenTrees).Where(x=>!string.IsNullOrWhiteSpace(x)).Any(x=>InstallationPaths.Same(InstallationPaths.Full(x),dir))) created.Add(dir); }
        }
    }
    public SetupResult Uninstall(string path)
    {
        if(!Gate.Wait(0)) throw new IOException("Another setup operation is active.");
        try
        {
            var target=ValidateTarget(path); var state=ReadInstalled(target) ?? throw new IOException("No recognized ownership manifest; nothing was removed.");
            if(processes.IsRunning(System.IO.Path.Combine(target,ProductIdentity.Executable))) throw new ApplicationRunningException();
            _ = registry.Capture(target); // Validate exclusive ownership before removing any file.
            var warnings=new List<string>();
            foreach(var file in state.Files.Where(x=>!InstallationPaths.Same(x.Path,System.IO.Path.Combine(target,"Uninstall.exe")))) DeleteOwned(file);
            registry.Remove(state);
            var uninstaller=state.Files.SingleOrDefault(x=>InstallationPaths.Same(x.Path,System.IO.Path.Combine(target,"Uninstall.exe")));
            if(uninstaller is not null) DeleteOwned(uninstaller);
            File.Delete(System.IO.Path.Combine(target,ProductIdentity.ManifestName));
            RemoveEmpty(state.CreatedDirectories,target);
            return new(true,warnings.AsReadOnly());
            void DeleteOwned(OwnedFile file)
            {
                ValidateOwnedPath(file.Path,target); InstallationPaths.CheckAncestors(file.Path);
                if(!File.Exists(file.Path)) return;
                if(InstallationPaths.Hash(file.Path)!=file.Sha256) { warnings.Add("Modified file retained: "+file.Path); return; }
                File.Delete(file.Path);
            }
        }
        finally { Gate.Release(); }
    }
    private void ValidateOwnedPath(string path,string target)
    {
        var full=InstallationPaths.Full(path);
        if(!(InstallationPaths.Within(full,target) && !InstallationPaths.Same(full,target)) && !InstallationPaths.Same(full,InstallationPaths.Full(environment.StartShortcut)) && !InstallationPaths.Same(full,InstallationPaths.Full(environment.DesktopShortcut))) throw new IOException("Ownership entry escapes application/shortcut boundaries.");
    }
    private void ValidateCreatedDirectory(string path,string target)
    {
        var full=InstallationPaths.Full(path);
        if(!InstallationPaths.Within(full,target) && !InstallationPaths.Within(target,full) && !InstallationPaths.Same(full,System.IO.Path.GetDirectoryName(environment.StartShortcut)!)) throw new IOException("Invalid owned directory entry.");
        if(environment.ProtectedRoots.Concat(environment.ForbiddenTrees).Where(x=>!string.IsNullOrWhiteSpace(x)).Any(x=>InstallationPaths.Same(full,InstallationPaths.Full(x)))) throw new IOException("Owned directory overlaps a protected root.");
    }
    private void RemoveEmpty(IEnumerable<string> paths,string target)
    {
        foreach(var path in paths.OrderByDescending(x=>x.Length))
        {
            ValidateCreatedDirectory(path,target); InstallationPaths.CheckAncestors(path);
            if(Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any()) Directory.Delete(path,false);
        }
    }
    private static void ValidateHash(string hash)
    {
        if(hash.Length!=64 || !hash.All(Uri.IsHexDigit)) throw new IOException("Invalid ownership/package SHA-256.");
    }
    private static void AtomicCopy(string source,string target,string? expected,List<string> temporaries,string expectedNewHash)
    {
        InstallationPaths.CheckAncestors(target);
        var temporary=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(target)!,".fileforge-setup-"+Guid.NewGuid().ToString("N")+".tmp");
        using(var output=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        { temporaries.Add(temporary); using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read); input.CopyTo(output); output.Flush(true); }
        if(InstallationPaths.Hash(temporary)!=expectedNewHash) throw new IOException("Staged file failed its package/rollback hash: "+target);
        var actual=File.Exists(target)?InstallationPaths.Hash(target):null;
        if(actual!=expected) throw new IOException("Destination changed during setup: "+target);
        InstallationPaths.CheckAncestors(target);
        if(expected is null) File.Move(temporary,target,false); else File.Replace(temporary,target,null);
    }
    private static void WriteMarker(InstalledState state,string marker,List<string> temporaries)
    {
        var temporary=marker+"."+Guid.NewGuid().ToString("N")+".tmp"; temporaries.Add(temporary);
        using(var output=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)) { JsonSerializer.Serialize(output,state,ProductIdentity.Json); output.Flush(true); }
        InstallationPaths.CheckAncestors(marker); File.Move(temporary,marker,true);
    }
}