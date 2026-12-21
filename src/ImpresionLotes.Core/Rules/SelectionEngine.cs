using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Ranges;

namespace ImpresionLotes.Core.Rules;

/// <summary>Resultado de aplicar una regla rápida al lote (RF-04).</summary>
public sealed record RuleApplicationResult
{
    /// <summary>Archivos a los que se aplicó la regla.</summary>
    public required int AppliedFileCount { get; init; }

    /// <summary>Archivos excluidos por no poder cumplir la regla (por ejemplo, “Este archivo no tiene página 2”).</summary>
    public required IReadOnlyList<BatchFile> ExcludedFiles { get; init; }

    /// <summary>Archivos saltados porque tienen marcas manuales y se pidió protegerlas (CU-03).</summary>
    public required IReadOnlyList<BatchFile> SkippedManualFiles { get; init; }

    /// <summary>Errores que impidieron aplicar la regla a algún archivo (por ejemplo, rango inválido).</summary>
    public required IReadOnlyList<string> Errors { get; init; }

    public bool HasErrors => Errors.Count > 0;
}

/// <summary>
/// Motor de reglas rápidas globales (RF-04). Aplica una misma selección a todos los
/// archivos del lote de un solo clic. La regla estrella es “Página N de cada archivo”.
/// Toda regla respeta las excepciones hechas a mano después: si se pide sobrescribir,
/// la aplicación avisa primero (la advertencia se arma con
/// <see cref="GetFilesWithManualSelection"/>).
/// </summary>
public sealed class SelectionEngine
{
    /// <summary>Archivos del lote con marcas manuales, para el aviso previo a sobrescribir (RF-04, CU-03).</summary>
    public static IReadOnlyList<BatchFile> GetFilesWithManualSelection(IReadOnlyList<BatchFile> files) =>
        files.Where(f => f.HasManualSelection).ToList();

    /// <summary>
    /// Aplica la regla a todos los archivos.
    /// Con <paramref name="overwriteManualEdits"/> en falso, los archivos con marcas
    /// manuales se saltan sin tocar (la regla se aplica solo a los archivos sin ajustes).
    /// </summary>
    public RuleApplicationResult ApplyRule(IReadOnlyList<BatchFile> files, QuickRule rule, bool overwriteManualEdits = true)
    {
        var excluded = new List<BatchFile>();
        var skipped = new List<BatchFile>();
        var errors = new List<string>();
        var applied = 0;

        if (rule.Kind == QuickRuleKind.PageN && rule.PageNumber < 1)
        {
            return new RuleApplicationResult
            {
                AppliedFileCount = 0,
                ExcludedFiles = excluded,
                SkippedManualFiles = skipped,
                Errors = new[] { Messages.RulePageInvalid(rule.PageNumber) }
            };
        }

        foreach (var file in files)
        {
            if (!overwriteManualEdits && file.HasManualSelection)
            {
                skipped.Add(file);
                continue;
            }

            switch (rule.Kind)
            {
                case QuickRuleKind.None:
                    file.ClearSelection();
                    file.Warning = null;
                    applied++;
                    break;

                case QuickRuleKind.All:
                    SelectExactRange(file, Enumerable.Range(1, file.TotalPages));
                    applied++;
                    break;

                case QuickRuleKind.Even:
                    SelectExactRange(file, Enumerable.Range(1, file.TotalPages).Where(p => p % 2 == 0));
                    applied++;
                    break;

                case QuickRuleKind.Odd:
                    SelectExactRange(file, Enumerable.Range(1, file.TotalPages).Where(p => p % 2 == 1));
                    applied++;
                    break;

                case QuickRuleKind.PageN:
                    // Regla estrella: cada archivo queda con exactamente su página N.
                    // Los archivos con menos de N páginas no pueden cumplirla: aviso visible y
                    // exclusión de la impresión, con opción de elegir otra página a mano (RF-04).
                    file.ClearSelection();
                    if (file.TotalPages >= rule.PageNumber)
                    {
                        file.SelectPage(rule.PageNumber, SelectionOrigin.Rule);
                        file.Warning = null;
                    }
                    else
                    {
                        file.Warning = Messages.FileLacksPage(rule.PageNumber);
                        excluded.Add(file);
                    }
                    applied++;
                    break;

                case QuickRuleKind.Range:
                    var parse = PageRangeParser.Parse(rule.RangeText, file.TotalPages);
                    if (!parse.IsValid)
                    {
                        errors.AddRange(parse.Errors.Select(e => $"«{file.FileName}»: {e}"));
                        continue;
                    }
                    SelectExactRange(file, parse.Pages);
                    applied++;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), $"Regla no soportada: {rule.Kind}");
            }
        }

        return new RuleApplicationResult
        {
            AppliedFileCount = applied,
            ExcludedFiles = excluded,
            SkippedManualFiles = skipped,
            Errors = errors
        };
    }

    /// <summary>Reemplaza la selección del archivo por exactamente las páginas dadas, con origen “regla”.</summary>
    private static void SelectExactRange(BatchFile file, IEnumerable<int> pages)
    {
        file.ClearSelection();
        foreach (var page in pages)
            file.SelectPage(page, SelectionOrigin.Rule);
        file.Warning = null;
    }
}
