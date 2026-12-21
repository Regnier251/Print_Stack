# Impresión por lotes de PDF

Aplicación de escritorio para Windows que permite imprimir páginas concretas de un
lote de archivos PDF en una sola operación. Implementación de la *Especificación
de producto, versión 1.0* («Aplicación de Impresión por Lotes de PDF», diciembre
de 2026).

- **Plataforma:** Windows 10 21H2+ y Windows 11, 64 bits
- **Tecnología:** .NET 10 (LTS) · WPF · C# · patrón MVVM
- **Motor de PDF:** PDFium (vía PDFtoImage/SkiaSharp) para render; PDFsharp para combinar
- **Idioma de la interfaz:** español de México (`es-MX`)
- **Pruebas:** xUnit

## Estructura de la solución

```
ImpresionLotes.slnx
├── src/
│   ├── ImpresionLotes.Core/          Lógica de negocio, multiplataforma y sin dependencias
│   │   ├── Models/                   BatchFile, QuickRule, PrintOptions (tabla 5)
│   │   ├── Ranges/PageRangeParser    RF-05: sintaxis «1-3, 5, 8-» con validación en vivo
│   │   ├── Rules/SelectionEngine     RF-04: reglas rápidas y la regla estrella «Página N»
│   │   ├── Printing/                 RF-07/§8.2: secuencia de impresión y capacidades reales
│   │   ├── Summary/                  RF-06/RNF-04: resumen con hojas físicas
│   │   ├── Services/IPdfService      Abstracción del motor de PDF (implementación simulable)
│   │   ├── Messages.cs               Todos los textos es-MX (RNF-09)
│   │   └── PathUtil.cs               Nombres de archivo estilo Windows en cualquier SO
│   ├── ImpresionLotes.Presentation/  View models y abstracciones de UI (multiplataforma)
│   │   ├── ViewModels/               MainWindow / ArchivoItem / Pagina, con CommunityToolkit.Mvvm
│   │   ├── ContextoVistas.cs         IServiciosApp · IDialogos · IProgramadorUi · ICreadorMiniaturas
│   │   ├── Preferencias.cs           §7.3: preferencias record + IAlmacenPreferencias
│   │   └── IDialogos.cs              Todas las interacciones de ventana, como interfaces
│   └── ImpresionLotes.Wpf/           Solo Windows: ventanas e implementaciones
│       ├── MainWindow.xaml(.cs)      §7.1: una pantalla para agregar, revisar e imprimir
│       ├── DialogosWpf.cs            IDialogos/IProgramadorUi/ICreadorMiniaturas sobre WPF real
│       ├── AppServices.cs            Cableado de servicios (implementa IServiciosApp)
│       ├── Views/                    Resumen, Preferencias y vistas auxiliares
│       └── Services/                 PDFtoImage, cola de impresión, caché y preferencias
└── tests/
    ├── ImpresionLotes.Core.Tests/           Suite xUnit de la lógica de negocio (78)
    └── ImpresionLotes.Presentation.Tests/   Suite xUnit de los view models (39)
```

La solución compila completa (Core, Presentation, WPF y pruebas) tanto en Windows
como en Linux/macOS; se verificó en Linux con el SDK .NET 10.0.405: 0 errores, 0
advertencias y 117/117 pruebas aprobadas (78 de Core + 39 de Presentation). La
ejecución de la interfaz requiere Windows (WPF).

Los view models viven en `ImpresionLotes.Presentation` (net10.0, sin WPF): reciben
los servicios y los diálogos por interfaces (`IServiciosApp`, `IDialogos`), de modo
que la misma lógica que corre en Windows se prueba con xUnit en cualquier
plataforma, con simulaciones que registran cada aviso y cada ventana abierta.

## Cómo compilar

### En Windows (aplicación completa)

```powershell
dotnet build ImpresionLotes.slnx                # compila todo
dotnet run --project src/ImpresionLotes.Wpf    # ejecuta la aplicación
```

Requisitos: SDK de .NET 10 y Windows 10 21H2+ / Windows 11. El instalador (fase 5) se produce con
`dotnet publish -c Release -r win-x64` más la herramienta de empaquetado que se
elijia (MSI/EXE).

### En cualquier sistema operativo (pruebas y compilación)

```bash
dotnet build ImpresionLotes.slnx     # compila TODO, incluso el WPF (EnableWindowsTargeting)
dotnet test ImpresionLotes.slnx      # corre las 117 pruebas en cualquier plataforma
```

Las 117 pruebas corren sin Windows: el motor de PDF, la impresora, los diálogos y
el reloj quedan tras interfaces (`IPdfService`, `PrinterCapabilities`,
`IDialogos`). El proyecto WPF compila en Linux/macOS (útil para CI) pero solo
puede **ejecutarse** en Windows.

## Cobertura de la suite de pruebas

| Archivo de pruebas | Requisito de la especificación | Qué verifica |
|---|---|---|
| `PageRangeParserTests` | **RF-05** | Sintaxis «1-3, 5, 8-», guion final, errores en vivo con el total de páginas, ida y vuelta texto ↔ miniaturas |
| `SelectionEngineTests` | **RF-04**, CU-03 | Todas las reglas; regla estrella con N=2; exclusión con aviso «Este archivo no tiene página 2»; excepciones manuales y aviso previo a sobrescribir |
| `PrintJobBuilderTests` | **RF-07**, §6.2/§6.3/§6.8/§6.9 | Orden de la lista, orden inverso, intercalado (A B C, A B C vs A A A, B B B), copias globales y por archivo, trabajo combinado vs por archivo |
| `PrintSummaryCalculatorTests` | **RF-06**, **RNF-04**, CU-01 | Conteos exactos, prueba de carga de 1.000 páginas, hojas físicas a doble cara, avisos y contabilidad estructural resumen == impresión |
| `EffectiveOptionsResolverTests` | **RF-08**, tabla 9 | Ajuste a capacidades reales: sin dúplex automático, sin color, papel no soportado; avisos en español; integración con el resumen |
| `MainWindowViewModelTests` | **CU-01**, RF-01/02/04/06/07/08, §7.1 | Flujo estrella de extremo a extremo, duplicados ignorados, manejo de PDF protegido/dañado y continuación con archivos siguientes, reglas rápidas, resumen y opciones simple/avanzado |
| `ArchivoItemViewModelTests` | **RF-02**, **RF-05** | Campo de rangos sincronizado con miniaturas y modelo, texto inválido que no se envía a impresión, guion final «3-» hasta la última página, avisos en la fila |
| `PaginaViewModelTests` | **RF-03**, RNF-02 | Marcar/desmarcar como manual, sincronía con la ventana principal, miniatura en segundo plano con una sola petición a la caché, vista ampliada con archivo y página |

RNF-04 («el número de páginas del resumen coincide exactamente con las páginas
enviadas a impresión; cualquier discrepancia es un error bloqueante») no se
comprueba comparando dos cálculos independientes: la secuencia de impresión se
construye una sola vez (`PrintJobBuilder`) y el resumen se deriva de ella, de modo
que la coincidencia es estructural. Los tests aleatorios de `PrintSummaryCalculatorTests`
reproducen la mitigación descrita en la especificación («se prueba automáticamente
en cada entrega con lotes generados al azar»).

## Trazabilidad con la especificación

- **RF-01/RF-02** (carga y lista): `MainWindow.xaml.cs` (arrastrar carpetas y
  archivos, validación de duplicados) y `MainWindowViewModel`
  (`ImpresionLotes.Presentation`).
- **RF-03** (miniaturas): `PaginaViewModel` + `ThumbnailCache` (segundo plano y caché).
- **RF-04**: `SelectionEngine` + barra de reglas de `MainWindow.xaml`.
- **RF-05**: `PageRangeParser` + campo de rangos sincronizado de `ArchivoItemViewModel`.
- **RF-06/RF-07**: `ResumenImpresionWindow` + `PrintService` (envío directo a la
  cola, sin diálogo de Windows).
- **RF-08**: `PrinterCapabilities`/`EffectiveOptionsResolver` + `PrintService.Impresoras()`.
- **RF-10**: `PdfExportService` (PDFsharp, modo importación).
- **RF-11**: vista previa de `ResumenImpresionWindow` con el mismo render PDFium.
- **RNF-09**: todos los textos en `Core/Messages.cs`; cultura `es-MX` fijada en `App.xaml.cs`.
- **RNF-10**: sin telemetría; los únicos archivos en disco son preferencias y caché
  de miniaturas bajo `%APPDATA%\ImpresionLotes`.

## Decisiones de implementación (fase 1)

1. **Render con PDFtoImage en lugar del PdfiumViewer clásico.** El motor sigue
   siendo PDFium (el de Chromium, como exige la especificación), pero el paquete
   `PdfiumViewer` de NuGet dejó de recibir mantenimiento en 2016 y no tiene
   binarios compatibles con .NET 10; se usa `PDFtoImage` 6.0 (enlace mantenido de
   los mismos binarios de PDFium). La exportación a PDF combinado usa PDFsharp en
   modo importación, porque el enlace público de PDFium no expone combinación de
   páginas; los archivos originales nunca se modifican.
2. **Impresión por XPS.** El trabajo combinado se arma como `FixedDocument`
   (una página por hoja, ya escalada al papel elegido) y se envía con
   `PrintQueue.CreateXpsDocumentWriter`, que escribe directo en la cola de Windows
   sin abrir diálogo (RF-07).
3. **Puntos abiertos del anexo B**: nombre comercial e icono («la aplicación» por
   ahora), impresora de referencia para la fase 2 y certificado de firma de código
   para el instalador de la fase 5.
4. **View models en su propio proyecto (fase 4, pruebas).** Los view models se
   movieron a `ImpresionLotes.Presentation` (net10.0) y consumen ventanas y
   servicios por interfaces (`IDialogos`, `IServiciosApp`, `IProgramadorUi`,
   `ICreadorMiniaturas`). El proyecto WPF implementa esas interfaces con las
   ventanas reales (`DialogosWpf`); las pruebas las implementan con simulaciones
   que registran cada aviso y contestan lo que el caso necesita. Así la capa MVVM
   se prueba con xUnit en cualquier plataforma, no solo la lógica de Core.
