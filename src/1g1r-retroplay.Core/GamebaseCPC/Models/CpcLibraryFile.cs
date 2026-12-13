namespace _1g1r_retroplay.Core.GamebaseCPC.Models;

/// <summary>A file found under the GameBase <c>Games</c> folder, with its name already taken apart.</summary>
public sealed record CpcLibraryFile(CpcFileNameParts Parts, string FullPath, long Size);
