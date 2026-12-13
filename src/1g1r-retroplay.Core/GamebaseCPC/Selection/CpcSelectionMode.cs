namespace _1g1r_retroplay.Core.GamebaseCPC.Selection;

/// <summary>
/// Where the decision about which file to copy comes from. The two modes never mix: either the database is
/// trusted row by row, or the user's filters decide which row wins.
/// </summary>
public enum CpcSelectionMode
{
    /// <summary>
    /// Take every row as it stands. The database has no priority column, so this is not a ranking - it keeps
    /// every game and every sibling release the set ships.
    /// </summary>
    Mdb = 0,

    /// <summary>Keep the rows that pass the user's filters and pick a winner where two rows are the same game.</summary>
    User,
}
