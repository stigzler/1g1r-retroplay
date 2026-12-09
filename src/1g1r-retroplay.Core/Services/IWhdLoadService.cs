using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Selection;

namespace _1g1r_retroplay.Core.Services;

/// <summary>
/// Loads Retroplay WHDLoad DAT files and builds WHDLoad-Download-Tool lists.
/// </summary>
public interface IWhdLoadService
{
    DatParseResult LoadDat(string path);

    DatStatistics BuildStatistics(DatParseResult parseResult);

    SelectionResult Select(IReadOnlyCollection<WHDLoadArchive> archives, SelectionCriteria criteria);

    string BuildListContent(IEnumerable<WHDLoadArchive> archives, string? comment = null);

    void WriteList(string path, IEnumerable<WHDLoadArchive> archives, string? comment = null);

    string BuildReportContent(SelectionResult result, SelectionCriteria criteria, string? sourceDat = null);

    void WriteReport(string path, SelectionResult result, SelectionCriteria criteria, string? sourceDat = null);
}
