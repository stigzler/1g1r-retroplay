using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Parsing;
using _1g1r_retroplay.Core.WHDLoad.Selection;

namespace _1g1r_retroplay.Core.Services;

/// <inheritdoc />
public sealed class WhdLoadService : IWhdLoadService
{
    public DatParseResult LoadDat(string path) => DatParser.Parse(path);

    public DatStatistics BuildStatistics(DatParseResult parseResult)
    {
        ArgumentNullException.ThrowIfNull(parseResult);
        return DatStatisticsBuilder.Build(parseResult.Archives, parseResult.UnparsedFileNames.Count);
    }

    public SelectionResult Select(IReadOnlyCollection<WHDLoadArchive> archives, SelectionCriteria criteria) =>
        ArchiveSelector.Select(archives, criteria);

    public string BuildListContent(IEnumerable<WHDLoadArchive> archives, string? comment = null) =>
        LstWriter.BuildContent(archives, comment);

    public void WriteList(string path, IEnumerable<WHDLoadArchive> archives, string? comment = null) =>
        LstWriter.Write(path, archives, comment);

    public string BuildReportContent(SelectionResult result, SelectionCriteria criteria, string? sourceDat = null) =>
        SelectionReportWriter.BuildContent(result, criteria, sourceDat);

    public void WriteReport(string path, SelectionResult result, SelectionCriteria criteria, string? sourceDat = null) =>
        SelectionReportWriter.Write(path, result, criteria, sourceDat);
}
