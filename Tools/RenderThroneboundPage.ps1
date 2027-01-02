# Chạy từ thư mục gốc dự án bằng PowerShell 7 trên Windows.
param([switch]$Gallery)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$target=Join-Path $PWD 'Marketing/Thronebound'
$fonts=[Drawing.Text.PrivateFontCollection]::new()
$fonts.AddFontFile("$PWD/Assets/Game/Fonts/Ticketing.ttf")
$hud=[Drawing.Text.PrivateFontCollection]::new()
$hud.AddFontFile("$PWD/Assets/Game/Fonts/MultiTypeRegular/MultiTypePixel-RegularSC.otf")
$images=@{}
function Read-Texture($path){
    if(!$images[$path]){$images[$path]=[Drawing.Bitmap]::new("$PWD/Assets/Game/$path.png")}
    $images[$path]
}
function Start-Canvas($w,$h){
    $script:canvas=[Drawing.Bitmap]::new($w,$h)
    $script:g=[Drawing.Graphics]::FromImage($canvas)
    $g.InterpolationMode='NearestNeighbor'
    $g.PixelOffsetMode='Half'
    $g.TextRenderingHint='SingleBitPerPixelGridFit'
}
function Save-Canvas($name){
    $canvas.Save("$target/$name.png",[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $canvas.Dispose()
}
function Draw-Texture($im,$x,$y,$w,$h,$sx,$sy,$sw,$sh,$color='FFFFFF'){
    $t=[Drawing.ColorTranslator]::FromHtml("#$color")
    $m=[Drawing.Imaging.ColorMatrix]::new()
    $m.Matrix00=$t.R/255
    $m.Matrix11=$t.G/255
    $m.Matrix22=$t.B/255
    $attr=[Drawing.Imaging.ImageAttributes]::new()
    $attr.SetColorMatrix($m)
    $g.DrawImage($im,[Drawing.Rectangle]::new($x,$y,$w,$h),$sx,$sy,$sw,$sh,[Drawing.GraphicsUnit]::Pixel,$attr)
    $attr.Dispose()
}
function Draw-Plate($name,$x,$y,$w,$h,$tint){
    $im=Read-Texture "Art/Menu/$name"
    $dx=@($x,($x+16),($x+$w-16),($x+$w))
    $dy=@($y,($y+16),($y+$h-16),($y+$h))
    for($i=0;$i -lt 3;$i++){for($j=0;$j -lt 3;$j++){
        Draw-Texture $im $dx[$i] $dy[$j] ($dx[$i+1]-$dx[$i]) ($dy[$j+1]-$dy[$j]) ($i*8) ($j*8) 8 8 $tint
    }}
}
function Draw-Label($label,$x,$y,$size,$color,$family=$fonts){
    $f=[Drawing.Font]::new($family.Families[0],[single]$size,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
    $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$color"))
    $fmt=[Drawing.StringFormat]::new()
    $fmt.Alignment='Center'
    $fmt.LineAlignment='Center'
    $g.DrawString($label,$f,$brush,[Drawing.PointF]::new($x,$y),$fmt)
    $fmt.Dispose()
    $brush.Dispose()
    $f.Dispose()
}
$sprites=@{
    hall='Buildings/Blue Buildings/Monastery'
    fir='Terrain/Resources/Wood/Trees/Tree1'
    bush='Terrain/Decorations/Bushes/Bushe1'
    sheep='Terrain/Resources/Meat/Sheep/Sheep_Idle'
    gold='Terrain/Resources/Gold/Gold Stones/Gold Stone 4'
    blue='Units/Blue Units/Warrior/Warrior_Run'
    red='Units/Red Units/Warrior/Warrior_Run'
    archer='Units/Red Units/Archer/Archer_Idle'
    wood='Units/Blue Units/Pawn/Pawn_Run Wood'
}
function Draw-Actor($id,$x,$y,$scale=1,$frame=0,$tint='FFFFFF',$flip=$false){
    $im=Read-Texture "Images/Tiny Swords/$($sprites[$id])"
    $step=if($id -in 'gold','sheep','bush'){128}else{192}
    $w=[int]($step*$scale)
    $h=[int]($im.Height*$scale)
    $state=$g.Save()
    $g.TranslateTransform($x,$y)
    if($flip){$g.ScaleTransform(-1,1)}
    Draw-Texture $im (-$w/2) (-$h/2) $w $h ($frame*$step) 0 $step $im.Height $tint
    $g.Restore($state)
}
function Draw-Forest($width,$height){
    $grass=Read-Texture 'Images/Tiny Swords/Terrain/Tileset/Tilemap_color1'
    for($y=0;$y -lt $height;$y+=64){for($x=0;$x -lt $width;$x+=64){
        Draw-Texture $grass $x $y 64 64 64 64 64 64 '285654'
    }}
    $rng=[Random]::new(17)
    foreach($edge in 0,$width){
        $dir=if($edge){-1}else{1}
        for($y=-45;$y -lt $height+100;$y+=132){
            Draw-Actor fir ($edge+$dir*$rng.Next(60,109)) $y 0.85 2 '65A093'
            Draw-Actor fir ($edge+$dir*$rng.Next(0,44)) ($y+56) 1 0 '92CCB8'
        }
    }
}
function Draw-Title($mid,$y){
    Draw-Plate MenuPanel ($mid-254) $y 508 102 '0D1C28'
    Draw-Plate MenuRim ($mid-254) $y 508 102 'FFCF75'
    Draw-Label Thronebound $mid ($y+58) 86 'FFF2D6'
}
if($Gallery){
    . "$PSScriptRoot/ThroneboundGallery.ps1"
    foreach($im in $images.Values){$im.Dispose()}
    $fonts.Dispose()
    $hud.Dispose()
    return
}
foreach($width in 630,960){
    Start-Canvas $width 500
    Draw-Forest $width 500
    $mid=$width/2
    if($width -gt 630){
        Draw-Actor fir 208 226 1
        Draw-Actor fir 761 204 1
        Draw-Actor bush 203 412 1
        Draw-Actor sheep 775 393 1.4
    }
    Draw-Actor hall $mid 261 1
    Draw-Actor gold ($mid+155) 254 1.25
    Draw-Actor sheep ($mid-145) 253 1.2
    Draw-Actor wood ($mid-155) 332 1 2
    Draw-Actor bush ($mid+181) 331 1
    Draw-Actor archer ($mid-94) 412 1
    Draw-Actor blue ($mid+25) 441 1.25 1
    Draw-Actor red ($mid+136) 414 1.25 3 FFFFFF $true
    Draw-Title $mid 34
    if($width -eq 630){Save-Canvas cover}else{Save-Canvas thronebound}
}
Start-Canvas 520 116
Draw-Title 260 7
Save-Canvas logo
Start-Canvas 1600 900
Draw-Forest 1600 900
$shade=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(125,4,20,29))
$g.FillRectangle($shade,0,0,1600,900)
$shade.Dispose()
Save-Canvas forest
$labels='Beyond the treeline','The cost of a barracks','Hold the roads','Break the siege','Field guide','Four Rivals','Tech Tree'
$icons='fir','wood','red','red','sheep','red','archer'
for($k=0;$k -lt $labels.Count;$k++){
    Start-Canvas 720 106
    Draw-Plate MenuFace 40 19 640 72 'FFCF75'
    Draw-Plate MenuRim 40 19 640 72 'FFF2D6'
    Draw-Label $labels[$k] 360 54 32 '0D1C28' $hud
    $scale=if(!$k){0.5}else{1}
    Draw-Actor $icons[$k] 65 54 $scale
    Draw-Actor $icons[$k] 655 54 $scale 0 FFFFFF $true
    Save-Canvas "chapter-$($k+1)"
}
Start-Canvas 1720 174
Draw-Label 'Single-player real-time strategy' 860 38 44 'FFCF75'
Draw-Label 'How far can you march before nightfall?' 860 119 84 'FFF2D6'
Save-Canvas opening
$names='Wildfang Clan','Ironmaw Dominion','Reedhaven Alliance','Ashen Crown'
for($i=0;$i -lt 4;$i++){
    Start-Canvas 800 72
    Draw-Label $names[$i] 400 38 48 'FFCF75'
    Save-Canvas "name-$($i+1)"
}
foreach($im in $images.Values){$im.Dispose()}
$fonts.Dispose()
$hud.Dispose()
