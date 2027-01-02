$copy=@(
    @('Four rivals surround your Town Hall.', 'Build by day. Hold the roads at night.', 'Which stronghold will you take first?'),
    @('Follow the roads through the fog.', 'Look for gold and sheep near home.', 'Try a new map or replay the same seed.'),
    @('A builder means one less woodcutter.', 'Can you finish the barracks and train', 'a guard before the sun goes down?'),
    @('Put warriors on the front line.', 'Keep archers behind them and watch', 'the minimap for a second attack.'),
    @('Research upgrades for your army.', 'Break an enemy core to stop its raids.', 'Troops already on the road still fight.'),
    @('Click a unit or drag to select a group.', 'Click land to move, a resource to gather', 'or an enemy to attack.'),
    @('WASD or arrows to pan. Scroll to zoom.', 'Esc closes a panel or opens the menu.')
)
$target=Join-Path $PWD 'Marketing/Thronebound'
Add-Type -AssemblyName System.Drawing
$fonts=[Drawing.Text.PrivateFontCollection]::new()
$fonts.AddFontFile("$PWD/Assets/Game/Fonts/Ticketing.ttf")
$font=[Drawing.Font]::new($fonts.Families[0],64,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
$brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#FFF2D6'))
$fmt=[Drawing.StringFormat]::GenericTypographic.Clone()
$fmt.Alignment='Center'
$fmt.LineAlignment='Center'
$tags=for($i=0;$i -lt $copy.Count;$i++){
    $lines=$copy[$i]
    $name="detail-$i.png"
    $bitmap=[Drawing.Bitmap]::new(1280,($lines.Count*84+16))
    $g=[Drawing.Graphics]::FromImage($bitmap)
    $g.TextRenderingHint='AntiAliasGridFit'
    for($j=0;$j -lt $lines.Count;$j++){
        $line=$lines[$j]
        if($g.MeasureString($line,$font,2000,$fmt).Width -gt 1260){throw "Line too wide: $line"}
        $g.DrawString($line,$font,$brush,[Drawing.PointF]::new(640,(56+$j*84)),$fmt)
    }
    $bitmap.Save("$target/$name",[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bitmap.Dispose()
    '<p style="text-align: center;"><img src="'+$name+'" alt="'+($lines -join ' ')+'" style="display:block;margin:0 auto;width:100%;max-width:640px;height:auto"></p>'
}
$font.Dispose()
$fonts.Dispose()
$fmt.Dispose()
$brush.Dispose()
$tags
