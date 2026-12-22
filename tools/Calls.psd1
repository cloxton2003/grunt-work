@{
    # Run Calls.ps1 -List for installed voice names. Recording takes priority. Clear it to use Voice or DefaultVoice.
    DefaultVoice = 'Microsoft David Desktop'
    Rate = 1
    Pitch = -2
    Growl = $true

    Calls = @{
        WaveStart = @{ Recording = 'enemies_at_the_gate.mp3'; Voice = ''; Text = '<pitch absmiddle="1"><emph>Enemies</emph></pitch> at the <pitch absmiddle="-3"><emph>gate!</emph></pitch>' }
        Arrows = @{ Recording = 'quivers_empty.mp3'; Voice = ''; Text = 'Quivers <emph>empty!</emph>' }
        Ore = @{ Recording = 'more_ore.mp3'; Voice = ''; Text = 'More <emph>ore!</emph>' }
        Log = @{ Recording = 'need_more_wood.mp3'; Voice = ''; Text = 'Need more <emph>wood!</emph>' }
        Iron = @{ Recording = 'wheres_the_iron.mp3'; Voice = ''; Text = 'Where''s the <emph>iron?</emph>' }
        Kit = @{ Recording = 'patch_the_gate.mp3'; Voice = ''; Text = '<emph>Patch</emph> the gate!' }
        Tar = @{ Recording = 'fetch_the_tar.mp3'; Voice = ''; Text = 'Fetch the <emph>tar!</emph>' }
        Oil = @{ Recording = 'bring_the_oil.mp3'; Voice = ''; Text = 'Bring the <emph>oil!</emph>' }
    }
}
