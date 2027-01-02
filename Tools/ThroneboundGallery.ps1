# Dot-sourced by RenderThroneboundPage.ps1 -Gallery
function Draw-UnitSprite($unit,$x,$y,$scale,$tick=0,$flip=$false){
    $path=if($unit -eq 'Monk'){'Units/Purple Units/Monk/Idle'}
        elseif($unit -eq 'Lancer'){'Units/Black Units/Lancer/Lancer_Idle'}
        elseif($unit -in 'Warrior','Archer'){"Units/Red Units/$unit/$($unit)_Idle"}
        else{"Enemy/$unit/$($unit -replace ' ','')_Idle"}
    $im=Read-Texture "Images/Tiny Swords/$path"
    $s=$im.Height
    $frame=[Math]::Floor($tick*($im.Width/$s)/12)
    $size=[int]($scale*$s)
    $state=$g.Save()
    $g.TranslateTransform($x,$y)
    if($flip){$g.ScaleTransform(-1,1)}
    Draw-Texture $im (-$size/2) (-$size/2) $size $size ($frame*$s) 0 $s $s
    $g.Restore($state)
}
function Draw-Crest($mid,$y,$scale=1){
    $state=$g.Save()
    $g.TranslateTransform($mid,$y)
    $g.ScaleTransform($scale,$scale)
    foreach($side in -1,1){
        $s=$g.Save()
        $g.ScaleTransform($side,1)
        Draw-Plate MenuPanel 248 33 110 72 '711F34'
        Draw-Plate MenuRim 248 33 110 72 'DEA149'
        $g.Restore($s)
    }
    Draw-Plate MenuPanel (0-290) 9 580 118 '081520'
    Draw-Plate MenuRim (0-290) 9 580 118 'BC702D'
    Draw-Plate MenuPanel (0-290) 0 580 118 '102136'
    Draw-Plate MenuRim (0-290) 0 580 118 'FFCF75'
    Draw-Label THRONEBOUND 0 72 98 '9D5228'
    Draw-Label THRONEBOUND 0 66 98 'FFF0B8'
    # Vương miện pixel ở giữa, viền tối để tách khỏi nền cây.
    $rows=@('       g       ','      gyg      ','g      y      g','yy    yyy    yy','yyy  yyyyy  yyy','gyyyyyyryyyyyyg',' ggyyyrrryyygg ',' gyyyyyryyyyyg ',' ggggggggggggg ')
    $colors=@{g='C77C28';y='FFDA6B';r='DA4046';d='0A1828'}
    $brushes=@{}
    foreach($key in $colors.Keys){$brushes[$key]=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$colors[$key]))}
    foreach($edge in $true,$false){
        for($j=0;$j -lt $rows.Count;$j++){for($i=0;$i -lt 15;$i++){
            $key=[string]$rows[$j][$i]
            if($key -eq ' '){continue}
            $x=6*$i-45;$top=6*$j-41
            if($edge){$g.FillRectangle($brushes.d,($x-5),($top-5),16,16)}
            else{$g.FillRectangle($brushes[$key],$x,$top,6,6)}
        }}
    }
    foreach($b in $brushes.Values){$b.Dispose()}
    $g.Restore($state)
}
Start-Canvas 630 500
Draw-Forest 630 500
Draw-Actor hall 315 252 1
Draw-UnitSprite Monk 131 242 1.18
Draw-UnitSprite Archer 163 328 1.25
Draw-UnitSprite Lancer 258 421 1.24
Draw-UnitSprite Warrior 348 383 1.5
Draw-UnitSprite Minotaur 473 349 1.3 0 $true
Draw-UnitSprite Skull 499 212 1.2 0 $true
Draw-Crest 315 48 .77
Save-Canvas cover
Start-Canvas 1280 720
Draw-Forest 1280 720
foreach($x in 185,1095){
    Draw-Actor fir $x 104 1.25
    Draw-Actor fir $x 605 1.25
    Draw-Actor bush $x 364 1.4
}
Draw-Actor fir 385 165 1
Draw-Actor fir 895 165 1
Draw-Actor hall 315 318 1.45
Draw-Actor sheep 207 556 1.3
Draw-Actor gold 318 583 1.4
Draw-Actor wood 402 537 1.25 2
Draw-Actor bush 640 588 1.2
Draw-Actor bush 982 514 1.4
Draw-UnitSprite Monk 456 323 1.4
Draw-UnitSprite Archer 475 424 1.4
Draw-UnitSprite Lancer 569 545 1.44
Draw-UnitSprite Warrior 555 256 1.4
Draw-UnitSprite Shaman 994 295 1.3 0 $true
Draw-UnitSprite Troll 883 364 1.25 0 $true
Draw-UnitSprite Minotaur 787 506 1.25 0 $true
Draw-UnitSprite Skull 729 244 1.4 0 $true
Draw-UnitSprite Gnoll 946 575 1.4 0 $true
Draw-Crest 640 52
Save-Canvas play
$sets=[ordered]@{
    ranks=@('Warrior','Lancer','Archer','Monk')
    horde=@('Minotaur','Shaman','Troll','Gnoll','Bear','Skull','Gnome','Lizard','Thief','Spider','Snake','Panda')
}
foreach($id in $sets.Keys){
    $units=$sets[$id]
    $dir="Temp/Itch-$id"
    [IO.Directory]::CreateDirectory("$PWD/$dir") | Out-Null
    $cols=if($id -eq 'ranks'){4}else{6}
    $cell=768/$cols
    $height=if($cols -eq 4){176}else{148}
    for($t=0;$t -lt 12;$t++){
        Start-Canvas 768 ($height*$units.Length/$cols)
        $g.Clear([Drawing.ColorTranslator]::FromHtml('#0D1C28'))
        for($i=0;$i -lt $units.Length;$i++){
            $unit=$units[$i]
            $x=$cell*($i%$cols)
            $y=$height*[Math]::Floor($i/$cols)
            Draw-Plate MenuPanel ($x+4) ($y+4) ($cell-8) ($height-8) '193447'
            Draw-Plate MenuRim ($x+4) ($y+4) ($cell-8) ($height-8) '386070'
            $scale=switch($unit){
                Lancer {1.32}
                Troll {.47}
                Minotaur {.59}
                Shaman {.84}
                Lizard {.73}
                Bear {.75}
                Panda {.74}
                default {if($cols -eq 4){1.22}else{.99}}
            }
            $offset=if($unit -eq 'Lancer'){4}else{0}
            $clip=$g.Save()
            if($unit -eq 'Lancer'){$g.SetClip([Drawing.Rectangle]::new(($x+9),($y+10),($cell-18),($height-48)))}
            Draw-UnitSprite $unit ($x+$cell/2) ($y+($height-26)/2+$offset) $scale $t
            $g.Restore($clip)
            Draw-Label $unit ($x+$cell/2) ($y+$height-28) 24 FFCF75
        }
        $canvas.Save("$PWD/$dir/$($t.ToString('D3')).png",[Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose()
        $canvas.Dispose()
    }
    & "$PSScriptRoot/PackItchClip.ps1" -Frames $dir -Width 768 -Count 12 -Name $id -Delay 10
}
