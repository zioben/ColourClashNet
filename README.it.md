[English](./README.md) | **Italiano**

# ColourClashNet - Lavori in corso
[![CI](https://github.com/zioben/ColourClashNet/actions/workflows/ci.yml/badge.svg)](https://github.com/zioben/ColourClashNet/actions/workflows/ci.yml)

Un toolkit .NET 10 per convertire immagini moderne in figure visualizzabili da computer e console retro,
con quantizzazione del colore, riduzione della palette, emulazione dei modi video dei singoli hardware e dithering.

![La stessa immagine convertita per ZX Spectrum, Amstrad CPC, Commodore 64, Amiga e IBM EGA](./Images/Showcase/banner.png)

## Vetrina
Ogni immagine qui sotto è un risultato reale dello strumento, prodotto dalle pipeline JSON in [`Images/Showcase`](./Images/Showcase)
a partire da tre immagini della suite di test Kodak. I pixel sono ingranditi 2x (Hercules 1x); nessun ritocco manuale.

### Computer a 8 bit
| | | |
|-|-|-|
|**Originale**<br><img src="./Images/Showcase/8bit/original.png" alt="Originale">|**Commodore 64 multicolor**<br><img src="./Images/Showcase/8bit/c64-multicolor.png" alt="Commodore 64 multicolor">|**Commodore 64 FLI**<br><img src="./Images/Showcase/8bit/c64-fli.png" alt="Commodore 64 FLI">|
|**ZX Spectrum**<br><img src="./Images/Showcase/8bit/zx-spectrum.png" alt="ZX Spectrum">|**Amstrad CPC modo 0**<br><img src="./Images/Showcase/8bit/cpc-mode0.png" alt="Amstrad CPC modo 0">|**Commodore 64 testo PETSCII**<br><img src="./Images/Showcase/8bit/c64-petscii.png" alt="Commodore 64 testo PETSCII">|

### Computer a 16 bit
| | | |
|-|-|-|
|**Originale**<br><img src="./Images/Showcase/16bit/original.png" alt="Originale">|**Amiga OCS, 32 colori**<br><img src="./Images/Showcase/16bit/amiga-ocs-32.png" alt="Amiga OCS, 32 colori">|**Amiga Extra Half-Brite**<br><img src="./Images/Showcase/16bit/amiga-ehb.png" alt="Amiga Extra Half-Brite">|
|**Amiga HAM6**<br><img src="./Images/Showcase/16bit/amiga-ham6.png" alt="Amiga HAM6">|**Amiga OCS + copper**<br><img src="./Images/Showcase/16bit/amiga-copper.png" alt="Amiga OCS + copper">|**Amiga AGA HAM8**<br><img src="./Images/Showcase/16bit/amiga-ham8.png" alt="Amiga AGA HAM8">|
|**Atari ST, 16 su 512**<br><img src="./Images/Showcase/16bit/atari-st.png" alt="Atari ST, 16 su 512">|**Atari STE, 16 su 4096**<br><img src="./Images/Showcase/16bit/atari-ste.png" alt="Atari STE, 16 su 4096">|**Amiga AGA, 256 colori**<br><img src="./Images/Showcase/16bit/amiga-aga-256.png" alt="Amiga AGA, 256 colori">|

### Compatibili IBM PC
| | | |
|-|-|-|
|**Originale**<br><img src="./Images/Showcase/pc/original.png" alt="Originale">|**Hercules**<br><img src="./Images/Showcase/pc/hercules.png" alt="Hercules">|**CGA modo 4**<br><img src="./Images/Showcase/pc/cga.png" alt="CGA modo 4">|
|**CGA composito**<br><img src="./Images/Showcase/pc/cga-composite.png" alt="CGA composito">|**EGA**<br><img src="./Images/Showcase/pc/ega.png" alt="EGA">|**VGA modo 13h**<br><img src="./Images/Showcase/pc/vga.png" alt="VGA modo 13h">|

Per rigenerarle, dalla cartella del repository (il banner è composto da `Images/Showcase/make_banner.py`):
```bash
dotnet run --project ColourClash/ColourClash.csproj -- run Images/Showcase
```

### L'applicazione
![L'applicazione ColourClashNet](./Images/Readme/ColourClash.jpg?raw=true)

## Scopi
Questi strumenti servono a:
- creare immagini visualizzabili nei modi video di vecchi computer e console, con algoritmi di riduzione dei colori,
  quantizzazione del colore e dithering (IBM PC, Commodore 64, Amiga, Atari ST, Amstrad CPC, ZX Spectrum, console a tile);
- trasformare immagini in arte testuale (ASCII, CP437, PETSCII, ATASCII, mosaici a blocchi, braille);
- estrarre sprite (blob) da sprite sheet, impilarli o impacchettarli, e dividere i frame in parti condivise;
- tagliare gli sfondi in tile memorizzate una sola volta;
- esportare i risultati come dati macchina e codice sorgente, con programmi viewer separati (assembly e BASIC);
- concatenare ogni passo in pipeline JSON, eseguite dall'applicazione o dalla riga di comando.

## La ricetta della riduzione
Per ridurre i colori delle immagini sorgente per i modi video dei vecchi sistemi bisogna conoscere:
- Lo spazio colore del computer di destinazione, cioè il numero di bit che il sistema usa per rappresentare un colore.
Un'immagine sorgente ha di solito 3 canali (rosso, verde e blu) a 8 bit per canale, per un totale di 16 milioni di colori selezionabili.
I vecchi sistemi hanno di solito 3 canali a 3 o 4 bit, per un totale di 512 o 4096 colori selezionabili, o addirittura una palette fissa.
- Il numero massimo di colori visualizzabili nel modo video. La maggior parte dei computer mostra solo 16 colori sullo schermo.
- I limiti dell'hardware. La maggior parte dei computer usa trucchi per risparmiare RAM, come le tile (celle di attributi), i pixel raddoppiati o il cambio della palette a ogni scanline.

## Struttura della soluzione
| Progetto | Target | Contenuto |
|-|-|-|
| `ColourClashLib` | net10.0 | Libreria principale: colori impaccati, spazi colore (RGB, HSV, LAB, GRAY), palette, istogrammi, quantizzazione, trasformazioni di colore, dithering, tile, arte testuale, caricamento e salvataggio immagini (SkiaSharp), esportazione di dati macchina e codice sorgente (`Export/`), viewer (`Export/Viewers/`) |
| `ColourClashProcessing` | net10.0 | Elaborazione immagini: soglia globale sui colori, operatori morfologici, estrazione di run length, rilevamento dei blob (componenti connesse), impilamento e impacchettamento con mappe ROI, parti dei frame, tile di sfondo, pipeline JSON (`Pipeline/`) |
| `ColourClashSupport` | net10.0 | Facciata di logging (`LogMan`) su NLog, Trace e un evento per la UI |
| `ColourClashDrawings` | net10.0-windows | Componenti WinForms: renderer di bitmap con zoom, gestori di coordinate e mouse, gestore della pipeline di elaborazione, controllo `ColorAnalyzer`, conversioni GDI+ |
| `ColourClashNet` | net10.0-windows | Applicazione WinForms principale (un `ColorAnalyzer` per scheda) |
| `ModuleTester` | net10.0-windows | Banco di prova manuale per ogni trasformazione |
| `ColourClash` | net10.0 | Strumento a riga di comando `ColourClashNetCli`: esegue, valida e crea pipeline JSON |
| `XUnitTester` | net10.0-windows | Test xUnit v3 |

## Come si usa
Si crea una trasformazione di colore, la si configura con il suo record di opzioni, le si passa un'immagine di ingresso
e si ottiene l'immagine trasformata.

```csharp
using ColourClashNet.Color;
using ColourClashNet.Color.Dithering;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Imaging;

var source = ImageTools.LoadImage("input.png");

var transform = new ColorTransformClustering
{
    Options = new ClusteringOptions
    {
        MaxColors = 16,
        TrainingLoops = 10,
        Selection = ColorSelectionMode.EvaluateColorMean,
        DistanceMode = ColorDistanceEvaluationMode.RGB,
        Dithering = new DitherOptions { DitheringType = ColorDithering.FloydSteinberg },
    },
};

var result = transform.Process(source);            // or await transform.ProcessAsync(source)
if (result.IsSuccess)
{
    ImageTools.SaveImage(result.DataOut, "output.png", ImageSaveFormat.Png);
    Console.WriteLine($"{result.TransformationError:g4} in {result.ProcessingTimeMilliseconds:f0} ms");
}
else
{
    Console.WriteLine(result.Message);   // "Class.Method : what failed : nested cause"
}
```

`Process(source, reference, token)` è l'unico punto di ingresso (`ProcessAsync` lo esegue su un thread di lavoro):
carica le immagini, valida le opzioni, trasforma, applica il dithering e valuta l'errore.
Errori e annullamento sono restituiti nel risultato, mai lanciati come eccezioni.
Il record di opzioni sceglie anche l'algoritmo: `ColorTransformBase.CreateTransform(options)`
crea la `IColorTransform` corrispondente (`CreateTransform(ColorTransformType)` usa le opzioni predefinite).

Eventi di un'esecuzione, in ordine:

| Evento | Quando | Uso tipico |
|-|-|-|
| `StartProcessing` | per primo, prima di fare qualsiasi cosa | cambiare le opzioni con `SetOptions`, o annullare l'esecuzione |
| `Creating`, `Created` | attorno al caricamento delle immagini | riservati per usi futuri |
| `Processing` | opzioni valide, la trasformazione sta per partire | mostrare una finestra di avanzamento |
| `Progress` | un numero qualsiasi di volte, anche dalle trasformazioni annidate e dalle tile | percentuale di avanzamento e immagini intermedie |
| `Dithering` | prima del dithering finale (solo quando viene applicato) | esaminare l'immagine senza dithering |
| `Completed` | sempre per ultimo, anche in caso di errore o annullamento | risultato finale |

`Destroying` e `Destroyed` sono sollevati da `Dispose()` (riservati per usi futuri).
Ogni evento porta un `CancellationTokenSource` collegato all'esecuzione: annullarlo ferma l'elaborazione.

Un'istanza di trasformazione non è thread safe: elabora un'immagine alla volta.
I lavori concorrenti vanno eseguiti su istanze separate (la pipeline della UI, le tile e i passi annidati creano sempre le proprie).

### Opzioni
Ogni trasformazione è configurata da un `record` immutabile derivato da `TransformOptions`:

- **Impostazioni comuni** (`TransformOptions`): `DistanceMode`, `Dithering` (`DitherOptions`) e `UserPalette`
  (colori scelti dall'utente: mantenuti dalle riduzioni fast e clustering, usati come palette di destinazione dalle mappature a palette fissa).
- **Impostazioni specifiche**, un record per trasformazione: `ClusteringOptions`, `MedianCutOptions`, `FastOptions`,
  `QuantizationOptions`, `HsvOptions`, `ScanlineOptions`, `CgaOptions`, `VgaOptions`, `C64Options`,
  `AmigaOptions`, `CpcOptions`, `ZxOptions`, ...
- **I passi annidati** sono anch'essi opzioni: ad esempio `ScanlineOptions.ChunkReduction`, `VgaOptions.Reduction` e
  `AmigaOptions.BasePaletteReduction` accettano qualsiasi `ColorReductionOptions` (fast, median cut o clustering).
- **Le palette hardware** (CGA, EGA, CPC, C64, ZX ...) appartengono alla trasformazione e non sono mai salvate nelle opzioni.

Un valore si cambia con un'espressione `with`; la stessa istanza si può condividere liberamente:
```csharp
transform.Options = transform.Options with { MaxColors = 8 };
```

Le opzioni sono validate all'avvio dell'elaborazione (`Validate()`): valori non validi producono un risultato di errore
invece di un'eccezione. I preset si possono salvare e caricare in JSON con `TransformOptionsSerializer`:
```csharp
TransformOptionsSerializer.Save(transform.Options, "c64-multicolor.json");
var preset = TransformOptionsSerializer.Load("c64-multicolor.json");
var transform2 = ColorTransformBase.CreateTransform(preset);
```

La pipeline della UI (rimozione dello sfondo, quantizzazione, trasformazione) è descritta da `PipelineOptions`.

### Elaborazione

```mermaid
graph TD;
    Source_Image-->Background_Removal;
    Background_Removal-->Color_Quantization;
    Color_Quantization-->Transformation_Map;
    Transformation_Map-->Color_Reduction_Algorithm;
    Color_Reduction_Algorithm-->Dithering;
    Dithering-->Dither_FX;
    Dither_FX-->Output_Image;
```

Ogni `ColorTransformBase` esegue la stessa pipeline in `Process`:
1. carica l'immagine sorgente e quella di riferimento;
2. valida le opzioni (opzioni non valide danno un risultato di errore che elenca ogni problema);
3. `ExecuteTransform`: l'unico aggancio delle classi derivate, produce l'immagine ridotta;
4. dithering rispetto all'immagine di riferimento, quando è attivo e il risultato ha al massimo 256 colori;
5. valutazione dell'errore medio di colore (`TransformationError`, presente anche nel risultato insieme al tempo di elaborazione).

Le trasformazioni basate su una mappa di colori (fast, median cut, clustering, quantizzazione, mappature a palette, rimozione dello sfondo)
derivano da `ColorTransformMapBase<TOptions>` e implementano solo `CreateTransformationMap`.
`Type` viene sempre dalle opzioni (`TransformOptions.TransformType`).

Una trasformazione può saltare il passo 4 impostando `BypassDithering` dentro `ExecuteTransform`
(il flag viene azzerato a ogni esecuzione), quando applica il dithering da sola o quando il dithering non ha senso nel modo corrente:
ad esempio i modi a pixel larghi (CPC modi 0/3, C64 multicolor, CGA composito) applicano il dithering a metà risoluzione orizzontale,
prima di raddoppiare di nuovo i pixel.

### Rappresentazione dei colori
I colori sono memorizzati come valori `int` impaccati: i 24 bit bassi contengono il colore RGB888 (`0xRRGGBB`),
gli 8 bit alti un flag `ColorInfo` (maschera, tile, trasparente, non valido).
Ogni valore che non è un colore reale è negativo, quindi `value < 0` lo scarta rapidamente.

## Limitazioni
Gli algoritmi di elaborazione non gestiscono il canale alfa: il canale alfa viene scartato al caricamento dell'immagine,
e le larghezze dispari vengono completate a un numero pari di colonne.

## Da fare
- Sprite e sovrapposizioni di sprite (messi da parte per ora).
- I viewer sono stati eseguiti solo su emulatori (nastro ZX Spectrum, disco C64 BASIC con bitmap, disco CPC BASIC in MAME,
  disco di boot Amiga su OCS e AGA in FS-UAE e WinUAE), mai su macchine reali; i viewer AsmOne, Devpac, ACME e sjasmplus
  non sono stati eseguiti, e i sorgenti sjasmplus non vengono assemblati dai test.
- Alcuni dettagli hardware scritti a memoria (alcune palette e layout) vanno ancora verificati su documenti di riferimento.


## Funzionalità
### Quantizzazione
La quantizzazione riduce il numero di bit per canale di colore. Più basso è il valore, meno sfumature di colore restano.
|Livello di quantizzazione|Sfumature di rosso|Sfumature di verde|Sfumature di blu|Colori selezionabili in totale| Note |
|-:|-|-|-|-|-|
| 8-8-8 | 256 | 256 | 256 | 16.777.216 | Immagini a 24 bit, SVGA, Amiga AGA |
| 6-6-6 | 64  | 64  | 64  | 262.144 | Amiga HAM8, VGA |
| 5-6-5 | 32 | 64 | 32 | 65.536 | Hi Color a 16 bit |
| 5-5-5 | 32 | 32 | 32 | 32.768 | Hi Color a 15 bit, SNES |
| 4-4-4 | 16 | 16 | 16 | 4096 | Amiga OCS/ECS/HAM6, Atari STE, NeoGeo |
| 3-3-3 | 8 | 8 | 8 |  512 | Atari ST, Sega Genesis, PC Engine |
| 2-2-2 | 4 | 4 | 4 |  64 | EGA |
| 1-1-1 | 2 | 2 | 2 |  8  | Schemi di colore di base |

Per generare un'immagine per Sega Genesis va scelta la quantizzazione 3-3-3 prima di elaborare l'immagine.
I canali quantizzati replicano i bit alti nei bit bassi, così l'intera gamma di intensità resta disponibile (ad esempio `0xF` a 4 bit diventa `0xFF`).

| Immagine originale (22000 colori) | Quantizzazione 5-6-5 | Quantizzazione 4-4-4 | Quantizzazione 3-3-3 | Quantizzazione 1-1-1 |
|-:|-|-|-|-|
|![Alt text](./Images/Readme/Original.png?raw=true)|![Alt text](./Images/Readme/Q_565.png?raw=true)|![Alt text](./Images/Readme/Q_444.png?raw=true)|![Alt text](./Images/Readme/Q_333.png?raw=true)|![Alt text](./Images/Readme/Q_111.png?raw=true)|

### Distanza tra colori
La metrica usata per trovare il colore più vicino della palette è selezionabile (`ColorDistanceEvaluationMode`):
`RGB` (euclidea al quadrato), `RGBalt` (RGB con termini incrociati tra i canali che penalizzano gli spostamenti di tinta),
`HSV` (distanza circolare sulla tinta), `LAB` (ΔE CIE76) e `GRAY`.

### Dithering
Il dithering distribuisce su tutta l'immagine gli errori di approssimazione della riduzione dei colori. Dopo la riduzione, il dithering cerca di simulare i colori mancanti con le informazioni di colore rimaste. L'intensità del dithering si può regolare per ottenere risultati migliori.

| Famiglia | Algoritmi |
|-|-|
| Ordinato (Bayer) | 2x2, 4x4, 6x6, 8x8 |
| Diffusione dell'errore | Floyd-Steinberg, Atkinson, Burkes, Jarvis-Judice-Ninke, Sierra, Stucki, ScanLine (solo riga corrente) |

Un effetto post-dithering (`ColorDitheringFx`) può ripristinare una riga o colonna su due dall'immagine senza dithering,
producendo una fusione tipo scanline tra il risultato con dithering e quello semplice.

| Immagine a 16 colori senza dithering | Dithering ordinato 2x2 | Dithering ordinato 4x4 | Dithering Floyd-Steinberg | Dithering Jarvis, Judice e Ninke |
|-:|-|-|-|-|
|![Alt text](./Images/Readme/Dith_None.png?raw=true)|![Alt text](./Images/Readme/Dith_Ordered1.png?raw=true)|![Alt text](./Images/Readme/Dith_Ordered2.png?raw=true)|![Alt text](./Images/Readme/Dith_FS_HI.png?raw=true)|![Alt text](./Images/Readme/Dith_JN.png?raw=true)|

### Riduzione dei colori
Esistono molti algoritmi classici di riduzione dei colori. La maggior parte riduce semplicemente il numero di colori, altri cercano anche di adattare l'immagine sorgente ai limiti del modo video del sistema.

| Trasformazione | Classe | Descrizione |
|-|-|-|
| Quantizzazione | `ColorTransformQuantization` | Riduzione della profondità in bit dei canali |
| Fast | `ColorTransformFast` | Mantiene i colori più frequenti |
| Median cut | `ColorTransformMedianCut` | Divisione ricorsiva lungo il canale più ampio |
| Clustering | `ColorTransformClustering` | K-means con nuova semina dei cluster vuoti; i colori di riferimento fissi non si spostano mai |
| Palette fissa | `ColorTransformFixedPalette` | Colore più vicino di una palette utente |
| Palette potenziata | `ColorTransformFixedPaletteEnhanced` | Palette fissa più la media di ogni coppia di colori (dithering al 50% simulato) |
| Scanline | `ColorTransformScanLine` | Una palette per gruppo di righe (stile copper Amiga), palette indipendenti o condivise |
| Regolazione HSV | `ColorTransformLumSat` | Rotazione della tinta (qualsiasi valore, riportato sul cerchio dei colori), moltiplicatori di saturazione e luminosità; i pixel che non sono colori restano invariati |
| Rimozione sfondo | `ColorTransformBkgRemover` | Sostituisce i colori di sfondo selezionati |
| IBM PC | `ColorTransformHercules`, `ColorTransformCGA`, `ColorTransformEGA`, `ColorTransformVGA` | Hercules, CGA modi 4/5/6 e colori artefatto del composito, EGA 16 colori, VGA 256 colori (RGB666) |
| Commodore 64 | `ColorTransformCbm64` | Hires, Multicolor, FLI, Hires FLI, palette base e potenziata; modi testo PETSCII (`TextPetsciiUpper`, `TextPetsciiLower`) e modi testo multicolor (`TextPetsciiUpperMulticolor`, `TextPetsciiLowerMulticolor`); palette di riferimento |
| Commodore Amiga | `ColorTransformCbmAmiga` | HAM6, HAM8 (ogni scelta di pixel è valutata sui `HamLookahead` pixel successivi per ridurre le frange), Extra Half-Brite |
| Amstrad CPC | `ColorTransformAmstradCPC` | Modi 0, 1, 2 e 3 sulla palette a 27 colori |
| ZX Spectrum | `ColorTransformZxSpectrum` | Celle di attributi 8x8, palette normale/bright, regolazione automatica del seme |
| Console (tile) | `ColorTransformTilePalettes` | Tile con una tra poche palette globali: Mega Drive, Master System, Game Gear, NES, SNES modo 1, Game Boy, Game Boy Color, PC Engine, Neo Geo, o personalizzata |
| Arte testuale | `ColorTransformAsciiArt` | Ogni cella diventa il carattere e i due colori che la approssimano meglio (ASCII, CP437, PETSCII, ATASCII, ZX81, BBC, mosaici a blocchi, braille, set personalizzati) |

I modi a tile (C64, ZX Spectrum, scanline) usano `TileManager`, che divide l'immagine in celle e riduce i colori di ognuna in modo indipendente.

Note su alcuni modi:
- **CGA composito** (`Composite_0`, `Composite_1`): ogni coppia di pixel adiacenti del modo 4 appare su un monitor NTSC
  come uno di 16 colori artefatto. L'immagine viene dimezzata in orizzontale, mappata e sottoposta a dithering, poi raddoppiata di nuovo.
  Con `CgaOptions.OutputMode = RawImage` ogni colore artefatto è sostituito dai due pixel del modo 4 che lo generano
  (pixel sinistro nei bit alti, palette ad alta intensità); i modi a palette restituiscono l'immagine elaborata invariata.
  La vera palette RGBI a 16 colori è disponibile come `DebugPalette`.
- **Amiga HAM**: ogni pixel è un colore della palette base oppure il pixel precedente con un canale modificato.
  Scegliere in base al solo errore del pixel corrente produce frange di colore, quindi ogni scelta è valutata sul
  pixel corrente più i `AmigaOptions.HamLookahead` pixel successivi (predefinito 2, intervallo 0-4; 0 = il vecchio comportamento greedy).
- **I modi a pixel larghi** mantengono le larghezze dispari: l'immagine raddoppiata viene ritagliata alla larghezza della sorgente.
- **Palette di riferimento C64** (`C64Options.ReferencePalette`, file `ColorTransformCbm64_Palettes.cs`): `Default` (la palette usata finora),
  `Pepto`, `Colodore`, `Vice`, `C64S`, `Ccs64`, `Frodo`, oppure `Custom` (16 colori in `UserPalette`, nell'ordine dei codici colore C64).
  Le palette base e potenziata, i modi testo e le esportazioni vengono ricostruiti a partire da essa. I colori del VIC-II sono analogici:
  un'immagine fatta con un emulatore corrisponde meglio con la palette di quell'emulatore (ad esempio due schermate PETSCII fatte con VICE:
  errore 270 invece di 1213 con `Default`). I valori delle palette sono quelli pubblicati comunemente e vanno verificati
  sui file originali degli emulatori.
- **Testo multicolor C64**: una cella è un carattere normale o multicolor (coppie di pixel: sfondo, due colori condivisi
  `$D022` / `$D023`, colore della cella). Il bit 3 della color RAM seleziona il multicolor, quindi ogni colore di cella, anche dei
  caratteri normali, è 0-7: un'immagine disegnata in testo hires con i colori 8-15 peggiora in questo modo.

| | | |
|-:|-|-|
|Immagine originale (22000 colori)|||
|![Alt text](./Images/Readme/Original.png?raw=true)|||
|SVGA 256 colori|VGA 256 colori| EGA 16 colori|
|![Alt text](./Images/Readme/Alg_SVGA.png?raw=true)|![Alt text](./Images/Readme/Alg_VGA.png?raw=true)|![Alt text](./Images/Readme/Alg_EGA.png?raw=true)|
|AMIGA modo HAM8 | AMIGA modo HAM6| AMIGA OCS 16 colori con copper |
|![Alt text](./Images/Readme/Alg_HAM8.png?raw=true)|![Alt text](./Images/Readme/Alg_Ham6.png?raw=true)|![Alt text](./Images/Readme/Alg_Amiga_Copper.png?raw=true)|
|ATARI STE 16 colori | ATARI ST 16 colori||
|![Alt text](./Images/Readme/Alg_STE.png?raw=true)|![Alt text](./Images/Readme/Alg_ST.png?raw=true)||
|Commodore 64 modo HiRes|Commodore 64 modo LoRes||
|![Alt text](./Images/Readme/Alg_C641.png?raw=true)|![Alt text](./Images/Readme/Alg_C642.png?raw=true)||
|Zx Spectrum|Zx Spectrum alternativo||
|![Alt text](./Images/Readme/Alg_ZX.png?raw=true)|![Alt text](./Images/Readme/Alg_ZX2.png?raw=true)||
|Amstrad CPC Mode0|Amstrad CPC Mode1|Amstrad CPC Mode2|
|![Alt text](./Images/Readme/Alg_Amst0.png?raw=true)|![Alt text](./Images/Readme/Alg_Amst2.png?raw=true)|![Alt text](./Images/Readme/Alg_Amst3.png?raw=true)|

### Console (tile e palette)
`ColorTransformTilePalettes` (opzioni `TilePalettesOptions`, `$type` `TilePalettes`) emula le console a tile:
l'immagine viene tagliata in tile, e ogni tile (o area di attributi) usa una tra P palette globali di K colori.

| `System` | Colori | Palette | Tile |
|-|-|-|-|
| `MegaDrive` | RGB333 | 4 x 15 + backdrop | 8x8, fino a 2048 |
| `MasterSystem` | RGB222 | 2 x 16 | 8x8, 448 |
| `GameGear` | RGB444 | 2 x 16 | 8x8, 448 |
| `Nes` | palette NES fissa | 4 x 3 + sfondo universale, una palette per area 16x16 | 8x8, 256, senza flip |
| `SnesMode1` | RGB555 | 8 x 15 + backdrop | 8x8, 1024 |
| `GameBoy` | 4 tonalità | 1 x 4 | 8x8, 256, senza flip |
| `GameBoyColor` | RGB555 | 8 x 4 | 8x8, 512 |
| `PcEngine` | RGB333 | 16 x 15 + colore 0 condiviso | 8x8, senza flip |
| `NeoGeo` | RGB555 (approssimazione) | 256 x 15 + backdrop | 16x16 |
| `Custom` | `ColorDepth` o `UserPalette` (`FixedPalette`) | `Palettes` x `ColorsPerPalette`, `SharedColor` | `TileWidth` x `TileHeight`, `AreaWidth` x `AreaHeight`, `MaxTiles`, `AllowFlip` |

- Le palette sono calcolate con un k-means i cui centroidi sono palette: ogni area va alla palette che la disegna meglio,
  ogni palette viene ricalcolata sulle sue aree (`TrainingLoops`); i colori sono sempre colori dell'hardware.
- Le tile duplicate vengono eliminate (anche specchiate, quando l'hardware le specchia); oltre `MaxTiles` vengono raggruppate con un
  k-medoids nei colori delle loro palette, e il problema è segnalato come avviso.
- Prima ridimensionare l'immagine allo schermo della console (320x224, 256x240, 160x144 ...). Il dithering non viene usato.
- La trasformazione conserva una `TileMap` (tile, mappa con palette e flip, palette): esporta `Console.Binary`
  (tile `.chr`, `.map`, `.pal`, `.txt`) e `Console.C` (header C) nel layout di ogni console
  (piani e attribute table NES, righe e BGP Game Boy, piani Master System / Game Gear, piani SNES / PC Engine,
  pixel impaccati e word della name table Mega Drive, attributi Game Boy Color). Neo Geo e Custom usano layout generici.
  I layout seguono la documentazione pubblica e sono controllati dai test, non sulle console reali.
- Applicazione: scheda **Consoles**.

### Arte testuale
`ColorTransformAsciiArt` (opzioni `AsciiArtOptions`, `$type` `AsciiArt`) divide l'immagine in celle della dimensione dei glifi e
assegna a ogni cella il carattere di un set di caratteri, e i due colori della palette, con l'errore minore.
Gli errori del primo piano e dello sfondo sono indipendenti, quindi la ricerca è esatta e veloce (uno schermo PETSCII 40x25 con
256 caratteri e 16 colori in molto meno di un secondo); il lavoro lo fa `TextArtConverter`, che restituisce un `TextScreen`.

| Impostazione | Valori |
|-|-|
| `CharacterSet` | `Ascii`, `Cp437`, `PetsciiUpper`, `PetsciiLower`, `PetUpper`, `PetLower` (PET / VIC-20), `Atascii`, `BbcMicro`, `Zx81`, `Quadrants` (2x2), `Sextants` (2x3, stile teletext), `Braille` (2x4 punti, celle 8x16) |
| `CharacterSetFile` | set personalizzato: un descrittore `.charset.json` con la sua immagine di tile, oppure un file ROM 8x8 grezzo (ad esempio il tuo `chargen` del C64) |
| `Palette` | `Cga16`, `C64`, `Digital8`, `Mono`, `Atari`, `Custom` (= `UserPalette`) |
| `ColorMode` | `Free` (due colori per cella, testo PC), `FixedColors` (`ForegroundColor` / `BackgroundColor`), `SharedBackground` (uno sfondo per tutto lo schermo, scelto automaticamente con `AutoBackground`, come sul C64) |
| `ErrorMetric` | `Pixel` (colori esatti), `Luminance`, `Blurred` (confronta forme sfocate: il tipico aspetto dell'arte testuale) |
| `ForegroundColorCount` | primo piano limitato ai primi N colori della palette (8 per il VIC-20) |
| `AllowReverse`, `ExcludedCodes` | filtri sui caratteri |
| `ErrorDiffusion` | 0-1, l'errore di ogni cella viene distribuito alle celle successive (pesi Floyd-Steinberg) |

- L'immagine non viene ridimensionata: va ridimensionata prima a colonne x righe celle (320x200 per 40x25 celle 8x8, 640x200 per 80x25).
  L'uscita mantiene la dimensione della sorgente; l'ultima riga e l'ultima colonna di celle possono essere parziali.
- I codici sono quelli della memoria video: screen code Commodore, codici interni Atari, codici PC e ASCII.
- I modi testo del C64 eseguono la conversione con il set PETSCII, la palette C64 e uno sfondo condiviso
  (`C64Options.TextMetric`, `C64Options.TextErrorDiffusion`).
- **Applicazione**: la scheda **IBM** ha un gruppo **ASCII** per l'ASCII a 8 bit (code page 437): palette *Mono*
  (bianco su nero) o *CGA 16 colors* (due per carattere), algoritmo (*Pixel*, *Luminance*, *Blurred*), diffusione dell'errore
  e *Process*; la scheda **Text** mostra tutte le opzioni della trasformazione (qualsiasi set di caratteri).
- **Esportazione** (`TextScreen.Save`, passo di pipeline `ExportText`, pulsante *Save text...* nella scheda **Text** dell'applicazione):
  testo `.txt` UTF-8, arte ANSI `.ans` (16 colori, byte della code page 437 per il set CP437, UTF-8 altrimenti),
  dati di schermo C64 `.bin` (1000 screen code, 1000 valori della color RAM, colore di sfondo).
- **Set personalizzati**: `ColourClashNetCli charset PetsciiUpper --output petscii.png` scrive qualsiasi set come immagine di tile modificabile
  più il suo descrittore `petscii.charset.json` (dimensione dei glifi, colonne, primo codice, soglia, codici invertiti, testo Unicode).
- I set 8x8 sono generati dai sorgenti del font [Unscii](https://github.com/viznut/unscii) (pubblico dominio / CC0),
  che riproducono i font dei sistemi classici; i set a blocchi e braille sono generati dal codice.
  Le ROM originali non sono distribuite: una ROM in tuo possesso si può caricare con `CharacterSetFile`.

| | | |
|-|-|-|
|C64 modo testo PETSCII, 40x25|PC CP437, 16 colori, metrica sfocata, 40x25|ASCII, bianco su nero, metrica sfocata|
|![C64 PETSCII](./Images/Readme/Text_C64_Petscii.png?raw=true)|![PC ANSI](./Images/Readme/Text_PC_Cp437.png?raw=true)|![ASCII](./Images/Readme/Text_Ascii.png?raw=true)|

### Estrazione dei blob
`ColourClashProcessing.Blob.Blob` estrae gli sprite da uno sprite sheet:
1. una soglia globale separa il primo piano dai colori di sfondo selezionati (con tolleranza e inversione opzionale);
2. i pixel del primo piano vengono convertiti in run length orizzontali;
3. i run vengono raggruppati in blob con un'etichettatura delle componenti connesse basata sui run (union-find, connettività 4 o 8);
4. i blob vengono filtrati per dimensione.

Ogni blob si può ritagliare dall'immagine sorgente con una maschera a stampo, esportare come immagine separata (`BlobTools.ExportImages`),
impilare in un'unica immagine (`BlobTools.ReshapeVertical`) o impacchettare nel foglio di area minima
(`BlobTools.PackImages`: MaxRects con la regola bottom-left, senza rotazioni, provando diverse larghezze del foglio; `PackOptions` imposta il
padding, un multiplo della larghezza e una larghezza massima). Sugli sheet di picchiaduro a 16 colori usati per i test un foglio impacchettato
è pieno circa al 90%, ha metà dell'area della pila verticale, e richiede circa 0,1 s per 175 frame.

**Mappe ROI.** Una `RoiMap` (JSON) dice dove si trova ogni blob: `Blob.ToRoiMap()` dà i blob dell'immagine sorgente
(rettangolo, id, area); impilamento e impacchettamento danno il rettangolo di ogni blob nella nuova immagine insieme al suo rettangolo
nella sorgente, così ogni blob può essere ritagliato di nuovo (`RoiMap.Cut`) e ricondotto allo sheet originale.

Nell'applicazione, scheda **R.Eng.**: **Process** impila i blob in verticale; **Repack Blobs** ripete l'analisi e
li impila, o li impacchetta nel foglio più piccolo quando **Packed** è selezionato; **Save Blobs** salva ogni blob come PNG con
`{prefix}Blobs.json` (mappa ROI della sorgente) e `{prefix}Rois.json` (mappa ROI dell'immagine mostrata); **Frame Parts** ripete
l'analisi e mostra il foglio delle parti, con l'altezza e la larghezza minime delle fasce impostate in **Min H/W** delle [parti dei frame](#parti-dei-frame) (impacchettato quando **Packed** è selezionato), che
**Save Blobs** salva poi anche come `{prefix}Parts.png` con il suo descrittore `{prefix}Parts.json`.

```json
{
  "Version": 1, "Image": "", "Width": 63, "Height": 120, "Source": "sheet.png", "BackgroundColor": "#FF00FF",
  "Rois": [ { "Id": 1, "BlobId": 1, "Rect": { "X": 1, "Y": 99, "Width": 30, "Height": 20 },
              "Source": { "X": 5, "Y": 5, "Width": 30, "Height": 20 }, "Area": 600 } ]
}
```

Il rilevatore si configura, come le trasformazioni, con record immutabili:
```csharp
var blob = new Blob
{
    Options = new BlobOptions
    {
        Threshold = new ThresholdOptions { BackgroundColors = new[] { 0xFF00FF }, Tolerance = 0 },
        ConnectionMode = BlobConnectionModes.EightConnected,
        MinArea = 10,          // size limits set to 0 are disabled
    },
};
var result = blob.Process(spriteSheet);
blob.Options = blob.Options with { MinArea = 20 };
```

### Parti dei frame
Gli sprite sheet estratti dai giochi contengono ogni frame come immagine completa, mentre i giochi disegnavano molti frame da pezzi
condivisi (un busto sopra gambe diverse). `ColourClashProcessing.FrameParts.FramePartsDecomposer` trova questi pezzi nei
frame di un'immagine (i blob, di solito impilati dal passo `Blob`) e memorizza ognuno una sola volta. I frame sono i blob
dell'immagine (`FramePartsOptions.Threshold`, come in `BlobOptions`); due strategie li dividono (`Strategy`):

- **`Bands`** (predefinita): ogni frame diventa una pila di fasce orizzontali di righe intere.
  0. per primi si trovano i frame identici (stessa dimensione e stessi pixel): solo il primo viene analizzato, ogni copia riceve i suoi
     posizionamenti e `SameAs` (l'indice di quel frame) nel JSON; negli sheet qui sotto da 11 a 81 frame per personaggio
     sono copie;
  1. ogni riga riceve una chiave dai suoi pixel, dalla prima all'ultima colonna opaca, così lo stesso contenuto di riga ha la stessa chiave
     ovunque si trovi (allineamento a sinistra);
  2. le righe uguali di due frame vengono estese verso il basso finché restano uguali con lo stesso spostamento orizzontale: le
     fasce comuni più lunghe; anche le sequenze di righe di un frame che corrispondono allo stesso insieme di altri frame sono fasce (un busto
     condiviso da molti frame, gambe condivise da pochi);
  3. ogni fascia candidata viene cercata in tutti i frame; una copertura greedy prende per prima la fascia che risparmia più pixel,
     e le fasce di un frame non si sovrappongono mai; una fascia condivisa è alta almeno `MinBandHeight` righe (8), larga `MinBandWidth` colonne
     (8) e ha almeno `MinPartArea` pixel (16), e non lascia mai sopra o sotto un vuoto più sottile di `MinBandHeight`, così non
     restano fette sottili (un frame più basso di `MinBandHeight` resta intero);
  4. le righe rimaste in ogni frame diventano fasce residue, una per sequenza di righe; i residui uguali sono memorizzati una volta sola.
- **`Regions`**: parti di forma qualsiasi (regioni uguali a un altro frame o che corrispondono allo stesso insieme di frame, trovate tramite
  finestre di pixel con hash e voto sugli spostamenti), che possono sovrapporsi; i residui fino a `MinResidualPart` pixel (256) restano in
  una parte, quelli più grandi vengono divisi nei loro pezzi connessi.

Le parti vengono impilate o impacchettate nel foglio delle parti, e ogni frame viene ricostruito da esso e controllato (senza perdita). Il
risultato è il foglio delle parti più una `FramePartsMap` (JSON): il rettangolo di ogni parte nel foglio e, per ogni frame,
le parti da disegnare con la loro posizione rispetto all'ancora del frame (colonna sinistra, riga sotto l'ultima riga) e il rettangolo
del frame nella pila e nello sheet originale. `FramePartsDecomposer.Rebuild` ridisegna i frame.

| Sheet (16 colori) | Frame | Bands: pixel memorizzati | Bands: parti (condivise) | Regions: pixel memorizzati | Regions: parti (condivise) |
|-|-|-|-|-|-|
| Ryu | 175 | 65,8% | 152 (22) | 61,1% | 386 (114) |
| Ken | 174 | 62,9% | 141 (20) | 61,1% | 313 (133) |
| Chun-Li | 188 | 62,7% | 244 (65) | 51,5% | 494 (109) |
| Guile | 156 | 64,0% | 122 (14) | 60,3% | 288 (100) |
| Blanka | 169 | 68,9% | 281 (86) | 47,7% | 502 (121) |
| Vega | 164 | 47,3% | 101 (15) | 44,3% | 209 (80) |
| Zangief | 177 | 53,8% | 140 (28) | 50,2% | 413 (163) |
| T. Hawk | 188 | 58,7% | 163 (31) | 53,8% | 701 (195) |

Le fasce (con il minimo predefinito di 8 x 8) richiedono 0,1-0,6 s per sheet e circa 200-400 posizionamenti; minimi più piccoli memorizzano
qualche punto percentuale in meno con fette più sottili; le regioni risparmiano qualche punto in più con molte più parti, più piccole
(T. Hawk: 7000 posizionamenti). I posizionamenti non sono contati nei "pixel memorizzati". Vedi `docs/FrameParts-plan.md`.

### Tile di sfondo
Gli sfondi sono fatti di pezzi ripetuti (pavimenti, muri, finestre, mare): `ColourClashProcessing.BackgroundTiles.BackgroundTilesDecomposer`
taglia gli sfondi di un'immagine (i suoi blob, trovati come in `BlobOptions`) in tile di dimensione fissa e memorizza ogni
tile diversa una sola volta (`BackgroundTilesOptions`):

- `TileWidth` x `TileHeight`: qualsiasi dimensione, predefinita 16x16;
- `AllowFlipX`, `AllowFlipY` (attivi), `AllowRotate` (disattivo; passi di 90 gradi per le tile quadrate, 180 altrimenti): una tile disegnata
  specchiata o ruotata è la stessa tile memorizzata;
- `MaxTileError`: pixel di una cella che possono differire dalla tile memorizzata (0 = senza perdita);
- `OffsetMode`: `Blob` mette ogni blob su una griglia, con lo scostamento (da 0 alla dimensione della tile) che richiede meno tile nuove,
  e ogni cella della griglia è un posizionamento (una mappa di tile per blob, con la tile vuota dove il blob non ha pixel);
  `Tile` mantiene le righe di quella griglia ma sposta ogni tile lungo la sua riga per riusare tile già memorizzate (programmazione dinamica:
  meno tile, ma non una griglia regolare, e le tile possono sovrapporsi; fino a 4 passate sull'immagine, ognuna conoscendo le
  celle usate dalla precedente);
- nessun colore di sfondo (`Threshold.BackgroundColors` vuoto, il valore predefinito): tutta l'immagine è un unico sfondo, tagliato
  in tile come un unico blob (una schermata o la mappa di un livello); con i colori di sfondo i blob sono gli sfondi;
- i pixel fuori dai blob sono irrilevanti: una cella di bordo corrisponde a qualsiasi tile con gli stessi pixel dove c'è il blob,
  e riempie i pixel trasparenti della tile; i blob più piccoli di `MinBlobArea` (256) vengono ignorati;
- foglio delle tile: la tile 0 è sempre la tile vuota, poi le tile in ordine di primo utilizzo, `TilesPerRow` (16) per riga,
  `Padding` (0) pixel tra l'una e l'altra; i colori della sorgente vengono mantenuti.

Il risultato è il foglio delle tile più una `BackgroundTilesMap` (JSON): le tile, ogni sfondo (rettangolo, rettangolo originale
dalla mappa ROI, origine della griglia, colonne e righe) e ogni posizionamento (tile, posizione, rotazione, flip);
`BackgroundTilesDecomposer.Rebuild` ridisegna l'immagine, e la scomposizione la controlla pixel per pixel.
Applicazione: scheda **R.Eng.**, gruppo **Background Tiles** (usa i colori di sfondo e la soglia dell'analisi
dei blob; se non è scelto alcun colore di sfondo viene suddivisa in tile l'intera immagine); **Save Blobs** salva anche il foglio delle tile e il JSON.

Misurato su uno sheet 1666x3272 di 15 sfondi arcade (184 colori, 5021 celle 16x16 non vuote):

| Impostazioni | Tile memorizzate | Quota delle celle | Errore |
|-|-|-|-|
| senza flip, scostamenti `Blob` | 1909 | 38,0% | 0 |
| flip, scostamenti `Blob` (predefinito) | 1785 | 35,6% | 0 |
| flip e rotazioni | 1784 | 35,5% | 0 |
| flip, scostamenti `Tile` | 1452 | 28,6% | 0 |
| flip, `MaxTileError` 4 / 16 | 1735 / 1608 | 34,6% / 32,0% | 212 / 3038 pixel |
| 8x8, flip, scostamenti `Blob` / `Tile` | 6244 / 4930 | 32,0% / 25,0% | 0 |

Circa 2 s per sheet con gli scostamenti `Blob`, 3-4 s con gli scostamenti `Tile`. Vedi `docs/BackgroundTiles-plan.md`.

### Pipeline
Una pipeline è un file JSON con un elenco ordinato di passi; ogni passo lavora sull'immagine prodotta dal precedente.

| Passo (`$type`) | Impostazioni | Azione |
|-|-|-|
| `Load` | `File` | carica un'immagine (PNG, BMP, JPG ...) |
| `Crop` | `X`, `Y`, `Width`, `Height` | mantiene un'area dell'immagine |
| `Resize` | `Width`, `Height` (0 mantiene le proporzioni), `Mode` (`Nearest`, `Average`) | ridimensiona l'immagine |
| `Roi` | `Shape` (`Rectangle`, `Ellipse`, `Polygon`), `X`, `Y`, `Width`, `Height` oppure `Points`, `OutsideColor` | mantiene una regione di interesse; i pixel esterni prendono `OutsideColor` (un rettangolo mantiene tutti i pixel) |
| `Transform` | `Options`: qualsiasi record di opzioni di trasformazione (`$type` = `Clustering`, `C64`, `ZxSpectrum`, `Amiga` ...) | esegue una trasformazione |
| `Blob` | `Options` (colori di sfondo, tolleranza, connettività, filtri di dimensione), `Padding`, `Layout` (`Vertical`, `Packed`), `WidthAlign`, `MaxWidth`, `ExportFolder`, `ExportPrefix`, `RoiFile` | estrae gli sprite: l'immagine diventa gli sprite impilati o impacchettati; con `ExportFolder` ogni sprite viene salvato come PNG insieme a `{prefix}Blobs.json` (mappa ROI della sorgente) e `{prefix}Rois.json` (mappa ROI dell'immagine di uscita); `RoiFile` salva quest'ultima in qualsiasi posizione |
| `FrameParts` | `Options` (`Strategy`, `Threshold`, `MinBandHeight`, `MinBandWidth`, `MinPartArea`, `MinResidualPart`, `Passes`, `Layout`, `Padding`, `BackgroundColor` ...), `MapFile`, `RebuiltFile` | divide i frame dell'immagine (di solito dopo `Blob`) in parti condivise: l'immagine diventa il foglio delle parti; `MapFile` salva il descrittore, con il rettangolo originale di ogni frame quando il passo precedente era `Blob` |
| `FramePartsRebuild` | `MapFile` | l'immagine è un foglio di parti: ricostruisce i frame descritti da `MapFile` |
| `BackgroundTiles` | `Options` (`TileWidth`, `TileHeight`, `AllowFlipX`, `AllowFlipY`, `AllowRotate`, `MaxTileError`, `OffsetMode`, `Threshold`, `MinBlobArea`, `TilesPerRow`, `Padding`, `BackgroundColor` ...), `MapFile`, `RebuiltFile` | taglia gli sfondi (blob) dell'immagine in tile memorizzate una sola volta: l'immagine diventa il foglio delle tile; `MapFile` salva il descrittore, con il rettangolo originale di ogni blob quando il passo precedente era `Blob` |
| `BackgroundTilesRebuild` | `MapFile` | l'immagine è un foglio di tile: ricostruisce gli sfondi descritti da `MapFile` |
| `Save` | `File`, `Format` (`Auto`, `Png`, `Bmp`, `Jpg`, `IndexedBmp`), `Quality` | salva l'immagine corrente |
| `ExportText` | `File`, `Format` (`Auto`, `Text`, `Ansi`, `C64Screen`) | scrive lo schermo di testo dell'ultima trasformazione testuale (AsciiArt, modi testo C64) |
| `Export` | `Format` (vedi `formats`), `File`, `Options` | scrive il risultato in un formato macchina o di codice sorgente (vedi [Esportazione](#esportazione)) |
| `Viewer` | `Format` (vedi `formats`), `File`, `Options` (`DataFile`, `Name`, `Border`) | scrive il programma che mostra i dati esportati (vedi [Viewer](#viewer)) |

Ogni passo accetta un `Label` opzionale. I percorsi relativi sono relativi alla cartella del file di pipeline.

```json
{
  "Version": 1,
  "Name": "ZX Spectrum, autotune",
  "Steps": [
    { "$type": "Load", "File": "photo.png" },
    { "$type": "Resize", "Width": 256, "Height": 192, "Mode": "Average" },
    { "$type": "Transform", "Options": { "$type": "ZxSpectrum", "Autotune": "Fast" } },
    { "$type": "Save", "File": "output/photo-zx.png" }
  ]
}
```

- **Version**: i file registrano la versione del formato (`PipelineDefinition.CurrentVersion`); un file scritto da un
  programma più recente viene rifiutato con un messaggio chiaro, un file senza `Version` viene letto come versione 1.
- **I file scritti a mano** possono contenere commenti e virgole finali, usare maiuscole e minuscole a piacere e mettere `$type` ovunque.
- **I colori** si scrivono come `"#RRGGBB"` (i numeri vengono ancora letti, per i file più vecchi).
- Vengono scritte solo le impostazioni: i valori calcolati come `TransformType` sono omessi.
- Nel codice: `PipelineSerializer.Load/Save`, `PipelineDefinition.Validate()`, `new PipelineRunner().Run(pipeline, image)`
  (eventi dei passi, avanzamento delle trasformazioni, annullamento; gli errori sono restituiti nel risultato).

Esempi pronti all'uso sono in [`ColourClash/PipelineExamples`](./ColourClash/PipelineExamples/README.md), copiati accanto
agli eseguibili a ogni build: trasformazioni comuni, arte testuale, console, esportazioni e viewer, elaborazione e
impacchettamento dei blob, parti dei frame, tile di sfondo, regioni di interesse e combinazioni (ad esempio una foto per quattro piattaforme,
sprite nella palette del Game Boy).

**Riga di comando** (progetto `ColourClash`, eseguibile `ColourClashNetCli`):
```bash
ColourClashNetCli run PipelineExamples/Transformations/zx-autotune.json --input photo.png --output photo-zx.png
```
```bash
ColourClashNetCli validate PipelineExamples
```
```bash
ColourClashNetCli template ZxSpectrum --input photo.png --output out.png > my-pipeline.json
```
```bash
ColourClashNetCli list
```
```bash
ColourClashNetCli charset Cp437 --output cp437.png
```
```bash
ColourClashNetCli formats
```
`run` e `validate` accettano più file e cartelle (ogni `*.json` contenuto, tranne i descrittori di set di caratteri `*.charset.json`).
`charset` senza nome elenca i set di caratteri incorporati; `formats` elenca i formati di esportazione.
Con una sola pipeline, `--input` sostituisce il primo passo di caricamento e `--output` l'ultimo passo di salvataggio (vengono aggiunti se mancano),
`--verbose` stampa il log. Codici di uscita: 0 successo, 1 pipeline fallita o non valida, 2 riga di comando errata o file illeggibile.

**Interfaccia utente** (menu **Pipeline**):
- *Save current settings as pipeline*: ridimensionamento (quando è impostata una risoluzione), rimozione dello sfondo (quando sono scelti
  colori di sfondo), quantizzazione (quando non è RGB888) e l'ultima trasformazione eseguita; senza passi di caricamento e salvataggio,
  così il file funziona su qualsiasi immagine (`--input`, `--output` sulla riga di comando);
- *Run pipeline on current image*: esegue un file di pipeline sull'immagine della scheda, il risultato è l'immagine elaborata;
- *Run pipeline in a new tab*: per le pipeline che caricano la propria immagine.

### Viste delle immagini e regioni di interesse
Le immagini sorgente ed elaborata sono mostrate da viste `BitmapRender`:

| Mouse | Azione |
|-|-|
| Trascinamento con il tasto sinistro | scorre l'immagine; con uno strumento di forma attivo: disegna la ROI |
| Trascinamento con il tasto centrale | scorre l'immagine |
| Rotellina | zoom (25% per scatto nello zoom manuale) |
| Doppio clic sinistro | riporta l'immagine alla posizione iniziale (anche "Reset position" nel menu contestuale) |
| Clic destro | menu contestuale: zoom, reset della posizione, strumenti di forma, griglia, prelievo colori |

Una regione di interesse (ROI) si disegna con il tasto sinistro, dopo aver scelto uno strumento nella barra degli strumenti
(Freehand, Rectangle, Ellipse, Polygon; i nomi dei pulsanti sono nei tooltip) o nel menu contestuale:
- Freehand, Rectangle, Ellipse: trascinare per disegnare;
- Polygon: clic per aggiungere vertici; doppio clic, clic sul primo vertice o "Close polygon" nel menu contestuale per chiuderlo;
- una volta disegnata la ROI lo strumento si disattiva e il tasto sinistro torna a scorrere l'immagine;
- trascinare una maniglia (angoli e punti medi dei lati del riquadro, vertici del poligono) per ridimensionare o modificare la forma, in qualsiasi momento;
- trascinare la maniglia rotonda al centro per spostare tutta la ROI.

**Griglia**: il pulsante della griglia nella barra degli strumenti (o *Grid > Show grid* nel menu contestuale) disegna una griglia di pixel sull'immagine,
con uno stile di linea per livello: 8 pixel punteggiata, 16 tratto punto punto, 64 tratto punto, 128 continua.
I livelli troppo fitti per lo zoom corrente sono nascosti.
**Snap to grid** (pulsante nella barra degli strumenti, la freccia sceglie 8, 16, 64 o 128) allinea alla griglia gli angoli della ROI, i vertici dei poligoni,
le maniglie spostate e la ROI spostata; i tracciati a mano libera non vengono allineati.
Le impostazioni della griglia sono condivise dalle viste sorgente ed elaborata.

La ROI è conservata in coordinate dell'immagine (`ColourClashNet.Imaging.Shapes.RoiShape`), quindi segue zoom e scorrimento,
ed è condivisa dalle viste sorgente ed elaborata. Rettangoli ed ellissi si allineano ai pixel interi.
Mentre una ROI viene disegnata o modificata, la sua dimensione in pixel dell'immagine è mostrata accanto, e la barra di stato la mostra sempre.

**Extract Shape** apre la ROI in una nuova scheda, con la dimensione mostrata. Un rettangolo mantiene tutti i pixel del suo riquadro;
per le altre forme i pixel fuori dalla forma prendono il colore di sostituzione dello sfondo,
così la rimozione dello sfondo può eliminarli.

### Esportazione
Immagini:
- PNG, BMP e JPG tramite SkiaSharp (`ImageTools.SaveImage`);
- BMP indicizzato a 8 bit con allineamento opzionale della larghezza (`ImageTools.SaveImageAsIndexedBitmap`);
- schermi di testo come testo, arte ANSI e dati di schermo C64 (vedi [Arte testuale](#arte-testuale)).

Formati macchina e di codice sorgente (namespace `ColourClashNet.Export`, passo di pipeline `Export`, menu **Export** dell'applicazione).
Un'esportazione scrive **solo i dati**; i programmi che mostrano i dati sono i [viewer](#viewer).

| Id | File |
|-|-|
| `Code.C`, `Code.Cpp`, `Code.CSharp`, `Code.Python` | palette (0xRRGGBB) e pixel: indici (opzionalmente impaccati a 1/2/4 bit), RGB888 o RGB565; piatti o un array per riga; lista, tupla o `bytes` Python |
| `Text.Hex`, `Text.Csv`, `Text.Json`, `Text.Ppm`, `Text.Xpm` | dump esadecimale, CSV degli indici, JSON, PPM semplice, XPM |
| `Amiga.Bpl`, `Amiga.Ibpl` | bitplane sequenziali / interleaved, palette `.pal` (24 bit o 12 bit) |
| `Amiga.Palette` | solo la palette |
| `Amiga.Ilbm` | IFF ILBM: BMHD, CMAP, CAMG (HAM, EHB, hires, lace), BODY (ByteRun1 opzionale) |
| `Amiga.AsmOne` | dati AsmOne / AsmPro / Devpac: EQU, bitplane in chip RAM allineati con `CNOP` per il fetch mode (1x / 2x / 4x), palette come word a 12 bit o nibble alti / bassi AGA, palette per riga |
| `AtariSt.Degas`, `AtariSt.DegasElite`, `AtariSt.Neo` | Degas (`.pi1` / `.pi2` / `.pi3`, 32034 byte), Degas Elite compresso (`.pc1` ...), NEOchrome (`.neo`, 32128 byte) |
| `AtariSt.Raw`, `AtariSt.Devpac` | schermo da 32000 byte e palette da 16 word; sorgente dati Devpac / vasm |
| `C64.Koala` | Koala Painter (multicolor, 10003 byte) |
| `C64.Raw` | `.bitmap`, `.screen`, `.color` |
| `C64.Prg` | binario caricato a $5C00 (schermo, bitmap a $6000, color RAM, sfondo) per il viewer BASIC |
| `C64.Acme` | sorgente ACME `!byte` |
| `C64Text.Prg`, `C64Text.Acme` | schermo di testo PETSCII: binario a $C000 per il viewer BASIC (codici, colori, sfondo, i due colori multicolor), sorgente ACME |
| `Console.Binary`, `Console.C` | tile, mappa e palette delle console a tile (vedi [Console](#console-tile-e-palette)) |
| `Zx.Scr`, `Zx.Tap`, `Zx.Sjasm` | `.scr` da 6912 byte; nastro con lo schermo come blocco CODE (`LOAD "name" SCREEN$`); sorgente sjasmplus |
| `Cpc.Scr`, `Cpc.Raw`, `Cpc.Sjasm` | schermo da 16 KB con header AMSDOS, schermo grezzo, sorgente sjasmplus |

- **Dati macchina**: ogni formato lavora su un modello dei dati della macchina (`IndexedImage`, `AmigaPlanarImage`, `AtariStScreen`,
  `C64Bitmap`, `ZxScreen`, `CpcScreen`, `TextScreen`). Le trasformazioni conservano ciò che l'immagine non può dire
  (`IMachineDataSource`: la palette base HAM della trasformazione Amiga, gli schermi di testo); il resto viene codificato dall'immagine
  (`image.ToC64Bitmap(...)`, `image.ToAmigaPlanar(...)`, `image.ToAtariStScreen()`, `image.ToZxScreen()`,
  `image.ToCpcScreen(mode)`), con le impostazioni della trasformazione. I codificatori controllano i limiti della piattaforma:
  un'immagine che li viola viene comunque esportata con i colori consentiti più vicini, e i problemi sono elencati come avvisi.
- **API tipizzata**: metodi di estensione sui modelli, ad esempio `c64.ToKoala()`, `planar.ToIlbm(true)`, `st.ToDegasElite(false)`,
  `zx.ToTap("photo")`, `indexed.ToSourceCode(CodeLanguage.C, options, "logo")`; `ExportRegistry` aggiunge la corrispondenza a runtime
  (`ForData` elenca i formati disponibili per un risultato) usata da pipeline, riga di comando e UI.
- **Descrizioni**: ogni file grezzo riceve un file `.txt` con lo stesso nome (`photo.bpl.txt`): sorgente, trasformazione,
  piattaforma, dimensione, profondità, byte per riga, layout, palette, avvisi. I sorgenti riportano lo stesso testo come commenti.
- **Atari ST**: bassa (320x200, 16 colori), media (640x200, 4) e alta (640x400, 2) risoluzione, scelta in base alla dimensione dell'immagine;
  word di palette per lo ST (3 bit per canale) o, con `AtariSte`, per lo STE (4 bit).

### Viewer
Un viewer è un programma che mostra i dati esportati. I viewer sono tenuti separati dalle esportazioni (namespace
`ColourClashNet.Export.Viewers`, `ViewerRegistry`, passo di pipeline `Viewer`, menu **Export > Viewers**): ognuno indica il
formato di esportazione dei dati che legge, e il passo viewer scrive solo il programma, tranne dove indicato "(inclusi)": il
viewer BASIC dello ZX Spectrum scrive un nastro, i loader BASIC del C64 un disco `.d64`, il loader BASIC del CPC un disco `.dsk` e il viewer
su disco di boot Amiga un `.adf`, ognuno con il programma e i dati, pronto da caricare in un emulatore.
Viewer in assembly per ogni piattaforma, viewer in BASIC per le macchine a 8 bit, e un disco avviabile per l'Amiga.

| Id | Linguaggio | Dati (esportazione) | Cosa fa |
|-|-|-|-|
| `Amiga.AsmOne` | AsmOne | `Amiga.AsmOne` | include i dati; copper list con palette e palette per riga; lores fino a 320x256: OCS/ECS (32 colori, EHB, HAM6) e AGA (64-256 colori, HAM8, palette a 24 bit); `LoadView` prima e dopo, così funziona anche da un Workbench AGA |
| `Amiga.Adf` | boot block 68000 | (inclusi) | disco avviabile da 880 KB per DF0:, senza bisogno di assembler: il boot block carica dal disco la copper list e i bitplane e li mostra; lores fino a 320x256: OCS/ECS (32 colori, EHB, HAM6, qualsiasi Kickstart dalla 1.2) e AGA (64-256 colori, HAM8, palette a 24 bit: A1200, A4000, CD32); il tasto sinistro del mouse prosegue il boot (volume OFS vuoto, shell AmigaDOS) |
| `AtariSt.Devpac` | Devpac / vasm | `AtariSt.Devpac` | include i dati; programma GEMDOS: risoluzione, palette, copia sullo schermo, un tasto esce e ripristina |
| `C64.Acme` | ACME | `C64.Acme` | include i dati a $2000, stub BASIC (`RUN`) |
| `C64.Basic` | BASIC V2 | (inclusi) | disco `.d64` pronto per `LOAD"*",8` e `RUN` (o l'avvio automatico dell'emulatore): il loader BASIC, poi l'immagine (`PIC`, il binario `C64.Prg`) letta con `LOAD"PIC",8,1`; banco VIC 1, copia della color RAM; listato `.bas` |
| `C64Text.Acme` | ACME | `C64Text.Acme` | copia screen code e colori, seleziona il set di caratteri |
| `C64Text.Basic` | BASIC V2 | (inclusi) | disco `.d64` con il loader BASIC e lo schermo (`SCREEN`, il binario `C64Text.Prg`): lo carica a $C000 e lo copia; listato `.bas` |
| `C64Text.BasicData` | BASIC V2 | (inclusi) | lo schermo in righe `DATA`: dati piccoli, nessun file di dati |
| `Zx.Sjasm` | sjasmplus | `Zx.Sjasm` | include i dati, li copia a $4000, scrive uno `.sna` |
| `Zx.Basic` | Sinclair BASIC | (inclusi) | nastro pronto per `LOAD ""`: programma BASIC (avvio automatico) con `LOAD "" SCREEN$`, poi lo schermo; listato `.bas` |
| `Cpc.Sjasm` | sjasmplus | `Cpc.Sjasm` | include i dati; chiamate al firmware per modo, inchiostri e bordo; `SAVEBIN` per &4000 |
| `Cpc.Basic` | Locomotive BASIC | (inclusi) | disco (`.dsk`, formato AMSDOS DATA) pronto per `RUN"DISC`: il loader ASCII `DISC.BAS` con `MODE`, `INK`, `BORDER`, `LOAD"SCREEN.SCR",&C000`, poi lo schermo; listato `.bas` |

- `DataFile` indica il file di dati (predefinito: il nome del file del viewer senza `-viewer`, con l'estensione del formato dei dati);
  `Name` le etichette del sorgente dei dati (predefinito: il nome del file di dati, come fa l'esportazione).
- **Assemblati dai test** (`TestAssemblers`): i viewer AsmOne (HAM6, EHB interleaved, scanline con palette nel copper),
  i dati AGA (fetch 4x) e il viewer Atari ST con **vasm** (`vasmm68k_mot`, `-Fhunkexe` / `-Ftos -devpac`), i viewer
  C64 con **ACME**; per ogni programma si controlla che contenga i dati esportati (bitplane, schermo, palette).
  I test trovano gli assembler tramite `VASM_M68K` / `ACME` o il PATH e vengono saltati se mancano; la CI li compila entrambi
  dai sorgenti. Non controllati: i sorgenti sjasmplus. Eseguiti su emulatori: il nastro ZX Spectrum, il viewer BASIC con bitmap
  del C64, il disco BASIC del CPC (MAME `cpc6128`) e il disco di boot Amiga (FS-UAE, WinUAE); nessun viewer è stato eseguito su una
  macchina reale.
- **Disco di boot Amiga** (`AmigaDisk`): il sorgente del boot block è in `AmigaDisk.BootSource` e i suoi byte in
  `AmigaDisk.BootCode` (`TestAssemblers` assembla il sorgente con vasm e li confronta). Provato in FS-UAE (A500 con il
  sostituto libero del Kickstart AROS): HAM6, EHB, 32 colori e palette per riga, poi il tasto del mouse e la shell AROS.
  Su un A1200 (AGA, FS-UAE con AROS): 256 colori, 64 colori e HAM8 con la palette a 24 bit (ogni colore catturato è
  un colore della palette), HAM6, poi il tasto del mouse e la shell AROS. Un disco di boot AGA è stato mostrato anche da WinUAE con una
  configurazione A1200. Non provato su un Amiga reale.
- **AGA nei viewer Amiga**: lores con fetch 1x (`FMODE` = 0) qualunque sia l'allineamento dei dati; 7-8 piani impostano
  `BPLCON0` BPU3, 6 piani senza EHB impostano `BPLCON2` KILLEHB, la palette va in banchi di 32 colori tramite `BPLCON3`
  (nibble alti, poi nibble bassi con LOCT). Ogni copper list scrive anche `BPLCON3`, `BPLCON4` e `FMODE` con i valori
  OCS/ECS, che l'OCS ignora. Le palette per riga restano solo OCS/ECS. I valori dei registri sono stati scritti a memoria e
  controllati solo in FS-UAE e WinUAE (da verificare su un Amiga AGA reale). Il viewer AsmOne è stato controllato con l'assembler GNU
  (solo la parte di codice), non con AsmOne o vasm.

### Logging
`LogMan` (progetto `ColourClashSupport`) scrive ogni messaggio su `System.Diagnostics.Trace`, su un file NLog a rotazione
(`./Logs/Log.txt`, archiviato oltre 4 MB in `./Logs/LogsArchive`) e sull'evento `LogMan.OnLogMessage`, usato dalla UI.
Ogni riga riporta ora, livello e `Class.Method`:
```
2026-11-21 22:30:24.218 | Debug | ColorTransformBase.Process : ColorReductionClustering : processing completed in 243 ms : 16 colors, error 7504
```

| Livello | Contenuto |
|-|-|
| `Fatal`, `Exception`, `Error` | Errori, con la causa annidata e il dump dell'eccezione |
| `Warning` | Condizioni gestite, ad esempio operazioni annullate |
| `Message` | Operazioni principali della UI: trasformazione avviata/completata, blob trovati |
| `Debug` | Inizio di ogni passo pesante con i suoi parametri, completamento con tempo, colori ed errore, caricamento/salvataggio di file |
| `Trace` | Sotto-passi: opzioni complete, cicli del clustering, passi dell'autotune ZX, riepiloghi delle tile |

`LogMan.MinLogLevel` sceglie il livello minimo e si può cambiare in qualsiasi momento (le applicazioni partono da `Message`).
Usare `LogMan.IsDebugEnabled`/`IsTraceEnabled` per evitare di costruire messaggi costosi.
Le trasformazioni non scrivono log dentro i cicli sui pixel, e le trasformazioni delle tile non registrano i loro passi
(`ColorTransformBase.LogProcessingSteps`): errori ed eccezioni vengono sempre registrati.

## Compilazione e test
```bash
dotnet build ColourClashNetSolution.sln
```

I progetti WinForms sono per Windows; sugli altri sistemi la soluzione si compila con `-p:EnableWindowsTargeting=true`,
ma la UI e il progetto `XUnitTester` funzionano solo su Windows. I test sono un eseguibile xUnit v3 self-hosted:
```bash
dotnet run --project XUnitTester/XUnitTester.csproj
```
I test degli assembler (`TestAssemblers`) richiedono vasm e ACME; senza di essi vengono saltati:
```bash
VASM_M68K=/path/to/vasmm68k_mot ACME=/path/to/acme dotnet run --project XUnitTester/XUnitTester.csproj
```
vasm: `make CPU=m68k SYNTAX=mot` nei sorgenti da http://sun.hasenbraten.de/vasm (l'autore ha cambiato la distribuzione
dei sorgenti a dicembre 2026: procurarli come indicato nella home page di vasm); ACME: https://github.com/meonwax/acme.

**Integrazione continua**: `.github/workflows/ci.yml` compila la soluzione, compila ACME e, quando la sua release si può
scaricare, vasm (MSYS2 / MinGW), esegue i test (compresi quelli degli assembler), poi valida ed esegue
ogni pipeline di esempio con lo strumento a riga di comando, a ogni push su `master` e sui branch `claude/...` (runner Windows, .NET 10).
Le immagini prodotte dagli esempi si possono scaricare dalla pagina dell'esecuzione (artefatto `sample-pipeline-results`, conservato 7 giorni).

**Release**: `.github/workflows/release.yml` si avvia a mano (Actions > Release > Run workflow) con un numero di
versione come `0.2.0` (è ammesso un suffisso come `0.2.0-beta`) e un flag di pre-release. Pubblica l'applicazione
(`ColourClashNet.exe`) e lo strumento a riga di comando con le sue pipeline di esempio (`ColourClashNetCli.exe`, `PipelineExamples`)
in un'unica cartella per Windows x64, self-contained (non serve installare .NET), e ne allega lo zip
(`ColourClashNet-v<version>-win-x64.zip`) a una release in **bozza** con le note generate dalle pull request
unite. Scaricare lo zip, provarlo, poi
pubblicare la bozza dalla pagina Releases: il tag `v<version>` viene creato alla pubblicazione. Gli eseguibili non sono
firmati, quindi Windows SmartScreen può avvisare al primo avvio ("Ulteriori informazioni" > "Esegui comunque"). Un push che modifica il
workflow su un branch `claude/...` esegue una prova a secco: stessa build, zip conservato come artefatto dell'esecuzione (`release-dry-run`), nessuna release.

I test non richiedono file esterni. Immagini di riferimento fatte sui sistemi reali, utili per confrontare i risultati,
sono in `Images/References/TestImages` (Amstrad CPC modi 0/1/2, CGA, C64 hires/multicolor/FLI/PETSCII,
Amiga EHB/HAM6/HAM8, ZX Spectrum).

## Convenzioni di codice
- Variabili locali, parametri e campi sono in camelCase e portano solo il nome, senza prefissi di tipo (`val`, non `sVal`).
- Le proprietà sono in PascalCase.
- Ogni classe mantiene `sC`/`sClass` (da `nameof(Class)`) e ogni metodo `sM`/`sMethod` (da `nameof(Method)`) per il logging con `LogMan`.
- I messaggi di log sono in inglese e iniziano con il tipo di trasformazione quando disponibile (`{Type} : ...`); nessun log dentro i cicli sui pixel.
- Codice, commenti e documentazione sono in inglese; tipi e membri pubblici sono documentati con commenti XML.

## Licenza
MIT, vedi [LICENSE.txt](./LICENSE.txt).

I set di caratteri 8x8 incorporati (`ColourClashLib/Imaging/Text/CharacterSetData.cs`) sono generati dai sorgenti del font
[Unscii](https://github.com/viznut/unscii) di viznut, rilasciati come pubblico dominio / CC0.
