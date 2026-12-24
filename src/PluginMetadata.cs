using System;
using System.IO;
using System.Reflection;

// Read metadata in a temporary domain so repeated upgrades can use the same
// assembly name without binding to a definition left by another package.
public sealed class PluginMetadata : MarshalByRefObject {
    public static void Validate(string path){
        var domain=AppDomain.CreateDomain("Moyu package check");
        try{
            var checker=(PluginMetadata)domain.CreateInstanceAndUnwrap(typeof(PluginMetadata).Assembly.FullName,
                typeof(PluginMetadata).FullName);
            if(!checker.HasEntry(path))throw new InvalidDataException("app.dll 缺少兼容的 MoyuPlugin 入口。");
        }catch(InvalidDataException){throw;}
        catch(Exception ex){throw new InvalidDataException("无法验证 app.dll，请使用兼容的 .NET Framework 应用包。",ex);}
        finally{AppDomain.Unload(domain);}
    }
    public bool HasEntry(string path){
        var domain=AppDomain.CurrentDomain;
        domain.ReflectionOnlyAssemblyResolve+=ResolveFrameworkAssembly;
        try{
            var sdk=Assembly.ReflectionOnlyLoadFrom(typeof(IMoyuApp).Assembly.Location);
            var entry=Assembly.ReflectionOnlyLoadFrom(path).GetType("MoyuPlugin",false);
            return entry!=null&&entry.IsPublic&&!entry.IsAbstract&&entry.GetConstructor(Type.EmptyTypes)!=null&&
                sdk.GetType("IMoyuApp").IsAssignableFrom(entry);
        }finally{domain.ReflectionOnlyAssemblyResolve-=ResolveFrameworkAssembly;}
    }
    static Assembly ResolveFrameworkAssembly(object sender,ResolveEventArgs args){
        var reference=new AssemblyName(args.Name);
        var token=reference.GetPublicKeyToken();
        if(token==null||token.Length==0)return null;

        // Bind by identity and accept the result only from the machine's GAC.
        // Package files and private assemblies are not dependency sources.
        var dependency=Assembly.ReflectionOnlyLoad(reference.FullName);
        if(!dependency.GlobalAssemblyCache)
            throw new FileLoadException("应用入口依赖非系统程序集。",reference.FullName);
        return dependency;
    }
}
