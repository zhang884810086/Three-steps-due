# Small, high-contrast in-game symbols. Run on Windows from any directory.
using namespace System.Windows
using namespace System.Windows.Media
using namespace System.Windows.Media.Imaging
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$visual = [DrawingVisual]::new()
$dc = $visual.RenderOpen()
function Ramp($colors, [double]$tilt=90) {
    $brush = [LinearGradientBrush]::new()
    $radians = $tilt * [Math]::PI / 180
    $dx = .5 * [Math]::Cos($radians)
    $dy = .5 * [Math]::Sin($radians)
    $brush.StartPoint = [Point]::new((.5-$dx),(.5-$dy))
    $brush.EndPoint = [Point]::new((.5+$dx),(.5+$dy))
    for ($i=0; $i -lt $colors.Count; $i++) {
        $brush.GradientStops.Add([GradientStop]::new(('#'+$colors[$i]),($i/($colors.Count-1))))
    }
    $brush
}
function Shape($fill, $path, $outline=$null, $weight=1) {
    $pen = $null
    if ($outline) { $pen=[Pen]::new($outline,$weight); $pen.LineJoin='Round'; $pen.StartLineCap=$pen.EndLineCap='Round' }
    $dc.DrawGeometry($fill,$pen,[Geometry]::Parse($path))
}
function Circle($fill,$x,$y,$r) {
    $dc.DrawEllipse($fill,$null,[Point]::new($x,$y),$r,$r)
}
# All designs use a 100 unit square. Leave a clear gutter for texture filtering.
$gold = Ramp 'FFFFF3','FFE779','FFAF11','FFF19D','CA5409' 63
$light = Ramp 'FFFFFF','FFFDAE','FFB41F' 90
$dc.PushTransform([ScaleTransform]::new(2.56,2.56))

# Frost – separate the six facets with navy channels.
Circle '#06183D' 50 50 49
Circle (Ramp '1843A1','071851','081043') 50 50 43
foreach ($angle in 0,60,120,180,240,300) {
    $dc.PushTransform([RotateTransform]::new($angle,50,50))
    Shape (Ramp 'FFFFFF','65F9FF','1181FF','85F8FF' 65) 'M50 2 L62 22 57 36 50 41 42 35 38 22Z' '#E9FFFF' 2.4
    Shape '#2575ED' 'M50 7 L59 22 50 34Z'
    Shape '#F9FFFF' 'M50 5 L50 32 42 21Z'
    Shape '#74F8FF' 'M50 20 L59 22 50 31Z'
    Shape '#80ECFF' 'M69 12 L70 19 65 22 64 16Z'
    $dc.Pop()
}
Circle '#050F47' 50 50 16
Shape (Ramp 'FFFFFF','B2FFFF','61ABFF','E3FFFF') 'M50 36 L62 43 62 57 50 64 38 57 38 43Z'
Shape (Ramp '4DB6FF','1338E9','0D1174' 50) 'M50 40 L59 45 59 55 50 60 41 55 41 45Z'
Shape '#FFFFFF' 'M44 45 L50 42 47 48 43 50Z'

# Phoenix – broad swept primaries, a hooked beak and a single ruby.
$dc.PushTransform([TranslateTransform]::new(100,0))
Circle (Ramp 'FF5E0C','AF0018','510019') 50 50 49
Circle (Ramp '530014','980018','3B0012') 50 50 44
Shape (Ramp 'FFA004','FF2410','A90013') 'M52 59 Q77 56 80 77 Q71 95 41 96 Q53 92 56 81 Q47 90 26 87 Q37 82 40 73Z' '#FFB31D' 2
foreach ($sign in 1,-1) {
    $dc.PushTransform([ScaleTransform]::new($sign,1,50,50))
    Shape (Ramp 'FFDD55','FF4F00','ED0013','8E000E' 70) 'M47 50 Q25 40 23 13 Q12 21 14 40 L8 32 Q0 64 37 74 L48 62Z' '#FFAB18' 2
    Shape $light 'M23 11 Q25 32 47 46 L44 56 Q15 39 23 11Z'
    Shape $gold 'M10 29 Q17 48 42 55 L40 62 Q12 56 10 29Z'
    Shape $gold 'M8 49 Q16 62 39 64 L39 70 Q19 70 8 49Z'
    Shape '#FF4610' 'M33 29 L43 38 39 45Z'
    $dc.Pop()
}
Shape $light 'M34 53 C32 36 39 24 49 23 Q41 18 42 7 Q48 16 57 16 L53 6 Q72 11 70 33 L67 29 Q66 40 61 41 Q61 33 55 33 Q44 33 49 46 L59 51Z' '#740606' 1.5
Shape '#F24800' 'M47 11 Q55 18 60 17 L62 22 Q51 20 47 11Z'
Shape '#730416' 'M54 24 L64 23 63 28Z'
Circle '#610319' 50 59 20
Circle $gold 50 59 18
Circle (Ramp 'FF6622','EC001A','940011','FF4700' 125) 50 59 13.5
Shape '#FFDD88' 'M40 56 L44 49 53 49 47 55Z'
Shape '#FF8122' 'M49 71 L59 60 58 67Z'
$dc.Pop()

# Moon dragon – a single teal coil enclosing a bright moon, with a gold horned profile.
$dc.PushTransform([TranslateTransform]::new(200,0))
Circle '#051733' 50 50 49
Circle (Ramp '034464','02132D','061537') 50 50 45
Shape (Ramp '05FFEB','007787','003F5B' 25) 'M47 9 C12 6 -8 56 28 81 Q17 68 21 50 Q24 26 53 20 L61 9Z' '#EBA528' 2.4
Shape '#49F9EB' 'M10 47 Q18 24 37 20 Q19 20 10 47Z'
Circle (Ramp 'FFFFFF','FFFBDC','FFCD57' 56) 40 52 17.5
Shape (Ramp '05EEDD','008A88','013557' 75) 'M74 26 C107 40 92 84 58 93 Q21 98 13 59 Q32 83 59 67 C74 58 62 47 64 39Z' $gold 3.2
Shape '#024362' 'M86 42 Q91 72 55 83 Q81 71 86 42Z'
Shape '#40FFE1' 'M75 47 Q77 72 42 78 Q64 69 75 47Z'
Shape $gold 'M39 82 Q69 86 87 58 Q77 86 39 88 L46 85Z'
Shape $gold 'M42 23 Q54 18 56 4 L60 16 Q75 12 80 8 L73 22 L90 22 L78 31 L94 40 L78 41 Q80 48 76 59 Q68 40 56 39 L50 41 L52 32 L39 32 L34 26Z' '#341D1A' 1.5
Shape '#FFFFDA' 'M38 25 L58 20 73 15 59 25 42 28Z'
Shape '#FEFFBE' 'M67 30 L83 25 75 32 87 37Z'
Shape '#012D40' 'M48 26 L65 21 56 29Z'
Circle '#49FFF7' 55 25.5 1.7
Shape '#042637' 'M38 28 Q44 30 58 30 L54 35 49 33 43 36Z'
Shape '#FFF8A9' 'M43 30 L48 30 45 36Z'
Shape '#FFEA76' 'M34 16 L36 21 41 22 36 24 34 29 32 24 27 22 32 21Z'
$dc.Pop()
$dc.Pop()
$dc.Close()
$bitmap = [RenderTargetBitmap]::new(768,256,96,96,[PixelFormats]::Pbgra32)
$bitmap.Render($visual)
$png = [PngBitmapEncoder]::new()
$png.Frames.Add([BitmapFrame]::Create($bitmap))
$file = [IO.File]::Create("$PSScriptRoot/../../Unity/Assets/StreamingAssets/Scenery/BoardCrests.png")
try { $png.Save($file) } finally { $file.Dispose() }
