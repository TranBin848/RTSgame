$ErrorActionPreference='Stop'
$copy=@(
    @('Build a village before the sun sets.', 'Four rival armies are closing in.'),
    @('Follow the roads to find gold and sheep.', 'Send woodcutters to the nearest pines.'),
    @('Every builder is one less woodcutter.', 'Can you train a guard before dusk?'),
    @('Let Lancers hold the road.', 'Keep Archers and Monks behind them.'),
    @('Destroy a rival keep to stop its raids.', 'Troops already on the road still fight.'),
    @('Click a unit or drag to select a group.', 'Click land to move or a target to act.'),
    @('Pan with WASD or arrows. Scroll to zoom.', 'Press Esc to close a panel or pause.'),
    @('Wildfang scouts for gaps in your guard.', 'Ironmaw sends thieves from the mines.'),
    @('Reedhaven guards its supply lines.', 'The Ashen Crown holds the final keep.'),
    @('Press T to explore 50 technologies.', 'Choose one synergy for the entire match.'),
    @('Give your Archers a wider volley with', 'Triple Shot, or hit groups with Arrow Rain.'),
    @('Research 12 technologies for Siege II.', 'Destroy the Relic Shrine to break the shield.')
)
$target=Join-Path $PWD 'Marketing/Thronebound'
Add-Type -AssemblyName System.Drawing
$fonts=[Drawing.Text.PrivateFontCollection]::new()
$fonts.AddFontFile("$PWD/Assets/Game/Fonts/Ticketing.ttf")
$font=[Drawing.Font]::new($fonts.Families[0],40,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
$brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#FFF2D6'))
$fmt=[Drawing.StringFormat]::GenericTypographic.Clone()
$fmt.Alignment='Center'
$fmt.LineAlignment='Center'

$tags=for($i=0;$i -lt $copy.Count;$i++){
    $parts=for($j=0;$j -lt 2;$j++){
        $line=$copy[$i][$j]
        $name=if($j){"detail-$i-b.png"}else{"detail-$i.png"}
        $sample=[Drawing.Bitmap]::new(1,1)
        $g=[Drawing.Graphics]::FromImage($sample)
        $g.TextRenderingHint='AntiAliasGridFit'
        $width=[int][Math]::Ceiling($g.MeasureString($line,$font,2000,$fmt).Width/2)+4
        $g.Dispose()
        $sample.Dispose()
        $bitmap=[Drawing.Bitmap]::new(($width*2),56)
        $g=[Drawing.Graphics]::FromImage($bitmap)
        $g.TextRenderingHint='AntiAliasGridFit'
        $g.DrawString($line,$font,$brush,[Drawing.PointF]::new($width,33),$fmt)
        $bitmap.Save("$target/$name",[Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose()
        $bitmap.Dispose()
        '<img src="'+$name+'" alt="'+$line+'" style="width:100%;max-width:'+[int]($width*1.2)+'px;height:auto">'
    }
    '<p style="text-align:center;line-height:1;margin:0 auto 18px">'+($parts -join ' ')+'</p>'
}
$font.Dispose()
$fonts.Dispose()
$fmt.Dispose()
$brush.Dispose()
$tags
