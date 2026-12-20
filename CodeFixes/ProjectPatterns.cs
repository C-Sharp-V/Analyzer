namespace CSharpV.CodeFixes;

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Adpt.Pattern;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// Gets the pattern list of a project: the list of its pattern file, if it has one, or the default list of the pattern library.
/// </summary>
internal static class ProjectPatterns
{
    /// <summary>
    /// The name of the pattern file, among the additional files of a project.
    /// </summary>
    public const string FileName = "CSharpV.Patterns.json";

    /// <summary>
    /// Gets the pattern list of a project.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The list read from the first additional file named <see cref="FileName"/>, case ignored, if the project has one and it is a valid pattern file; otherwise, the default list.</returns>
    /// <exception cref="OperationCanceledException">Cancellation is requested.</exception>
    public static async Task<PatternList> GetListAsync(Project project, CancellationToken cancellationToken)
    {
        if (project.AdditionalDocuments.FirstOrDefault(IsPatternFile) is not TextDocument PatternFileDocument)
            return PatternList.Default;

        SourceText Text = await PatternFileDocument.GetTextAsync(cancellationToken).ConfigureAwait(false);

        return await LoadAsync(Text, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsPatternFile(TextDocument document)
        => string.Equals(Path.GetFileName(document.Name), FileName, StringComparison.OrdinalIgnoreCase);

    // A code fix cannot report a problem, so an invalid pattern file is ignored, as if the project had none.
    private static async Task<PatternList> LoadAsync(SourceText text, CancellationToken cancellationToken)
    {
        using MemoryStream Stream = new(Encoding.UTF8.GetBytes(text.ToString()));

        try
        {
            PatternFile Content = await PatternFile.LoadAsync(Stream, cancellationToken).ConfigureAwait(false);

            return PatternList.TryCreate(Content, static _ => { }, out PatternList List) ? List : PatternList.Default;
        }
        catch (JsonException)
        {
            return PatternList.Default;
        }
    }
}
