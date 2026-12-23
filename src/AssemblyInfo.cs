using System.Reflection;

[assembly: AssemblyTitle("Shrimpen · 虾鸡观察簿")]
[assembly: AssemblyDescription("A desktop pet for Windows")]
[assembly: AssemblyProduct("Shrimpen")]
[assembly: AssemblyVersion(ShrimpenVersion.Current + ".0")]
[assembly: AssemblyFileVersion(ShrimpenVersion.Current + ".0")]
[assembly: AssemblyInformationalVersion(ShrimpenVersion.Current)]

internal static class ShrimpenVersion
{
    internal const string Current = "0.2.1";
}
