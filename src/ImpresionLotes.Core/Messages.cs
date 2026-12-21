namespace ImpresionLotes.Core;

/// <summary>
/// Todos los textos visibles por la persona usuaria, centralizados en español de México.
/// La interfaz nunca arma frases dispersas: consume estas constantes (RNF-09).
/// Fórmula de tres partes: qué pasó, qué significa y qué hacer (§7.4).
/// </summary>
public static class Messages
{
    // ── Barra de resumen y botones (§7.1, RF-06) ──────────────────────────────
    public const string DropZoneHint = "Arrastra tus PDF aquí";
    public const string DropZoneHintWithFiles = "Suelta aquí más PDF para agregarlos";
    public const string PrintButton = "Imprimir";
    public const string PrintButtonDisabledExplanation = "Marca al menos una página para poder imprimir";
    public const string PrintNowButton = "Imprimir ahora";
    public const string SaveAsPdfButton = "Guardar como PDF";
    public const string ChooseFilesButton = "Elegir archivos";
    public const string AdvancedModeLabel = "Modo avanzado";

    /// <summary>Barra inferior: “Se imprimirán {0} hojas de {1} archivos”.</summary>
    public static string SummaryBar(int hojas, int archivos) =>
        $"Se imprimirán {hojas} hojas de {archivos} archivos";

    /// <summary>Resumen de opciones en una línea: una cara · Carta · 1 copia · Intercalado.</summary>
    public static string OptionsLine(bool unaCara, string papel, int copias, bool intercalado) =>
        $"{(unaCara ? "Una cara" : "Doble cara")} · {papel} · {copias} {(copias == 1 ? "copia" : "copias")} · {(intercalado ? "Intercalado" : "Sin intercalar")}";

    // ── Carga de archivos (RF-01) ─────────────────────────────────────────────
    public static string FileNotPdf(string nombre) =>
        $"El archivo «{nombre}» no es PDF. Solo se aceptan archivos PDF; los demás se omiten.";
    public static string FileDamaged(string nombre) =>
        $"El archivo «{nombre}» está dañado o no se puede abrir. No se agregó a la lista; revisa que se haya descargado completo.";
    public static string FileProtected(string nombre) =>
        $"El archivo «{nombre}» está protegido con contraseña. Escribe la contraseña para poder ver sus páginas, o quítalo de la lista.";
    public static string FileDuplicate(string nombre) =>
        $"El archivo «{nombre}» ya está en la lista, no se agregó otra vez.";
    public static string FileMissing(string nombre) =>
        $"El archivo «{nombre}» ya no existe en su carpeta original. Reubícalo o quítalo del lote.";

    // ── Reglas rápidas (RF-04) ────────────────────────────────────────────────
    public static string FileLacksPage(int n) =>
        $"Este archivo no tiene página {n}";
    public static string ManualSelectionsWouldBeOverwritten(int cuantos) =>
        cuantos == 1
            ? "Hay 1 archivo con páginas marcadas a mano. Si aplicas la regla, esas marcas se sobrescribirán."
            : $"Hay {cuantos} archivos con páginas marcadas a mano. Si aplicas la regla, esas marcas se sobrescribirán.";
    public static string RulePageInvalid(int n) =>
        $"El número de página debe ser 1 o mayor; escribiste {n}.";

    // ── Rangos (RF-05) ────────────────────────────────────────────────────────
    public static string RangePageDoesNotExist(int pagina, int total) =>
        $"La página {pagina} no existe: el archivo tiene {total} {(total == 1 ? "página" : "páginas")}.";
    public static string RangeReversed(int inicio, int fin) =>
        $"El rango {inicio}-{fin} está al revés; escribe primero el número menor.";
    public static string RangeNotANumber(string texto) =>
        $"«{texto}» no es un número de página válido.";
    public static string RangeMissingNumber() =>
        "Falta un número en la lista de páginas.";
    public static string RangeTooSmall(int n) =>
        $"Los números de página empiezan en 1; escribiste {n}.";

    // ─ Resumen (RF-06) ────────────────────────────────────────────────────────
    public static string FileWithoutSelection(string nombre) =>
        $"«{nombre}» no tiene páginas marcadas y no se imprimirá.";
    public static string MixedPaperSizes(string tamaños) =>
        $"El lote mezcla tamaños de papel ({tamaños}). Cada hoja se ajustará al tamaño elegido.";

    // ─ Impresión (RF-07) ──────────────────────────────────────────────────────
    public static string PrinterOutOfPaper(string impresora) =>
        $"La impresora {impresora} se quedó sin papel. El trabajo quedó en pausa en la cola de Windows; al cargar papel continúa solo.";
    public static string PrinterOffline(string impresora) =>
        $"La impresora {impresora} no está conectada. Revisa que esté encendida y conectada, e inténtalo otra vez.";
    public static string PrintJobPartiallySent(string impresora, int hastaPagina) =>
        $"La impresora {impresora} se detuvo después de la página {hastaPagina}. El resto del lote sigue en la cola de Windows.";
    public static string PrintJobSent(int paginas) =>
        $"Impresión enviada: {paginas} páginas.";
    public static string PrintJobFailed(string impresora, string detalle) =>
        $"No se pudo completar el trabajo en la impresora «{impresora}». Verifica que los PDF estén disponibles y que la impresora esté lista. Detalle: {detalle}";
    public static string PrintJobName(DateTime fecha, int paginas) =>
        $"Lote {fecha:yyyy-MM-dd} — {paginas} páginas";

    // ─ Opciones efectivas (RF-08, riesgo de controladores) ───────────────────
    public static string PrinterNoAutoDuplex(string impresora) =>
        $"La impresora {impresora} no imprime a doble cara de forma automática; el lote saldrá a una cara.";
    public static string PrinterPaperNotSupported(string impresora, string papelPedida, string papelUsada) =>
        $"La impresora {impresora} no tiene papel {papelPedida}; se usará {papelUsada}.";
    public static string PrinterNoColor(string impresora) =>
        $"La impresora {impresora} no imprime a color; el lote saldrá en escala de grises.";

    // ─ Exportar a PDF (RF-10) ─────────────────────────────────────────────────
    public static string PdfExported(string ruta) =>
        $"PDF guardado: {ruta}";
}
