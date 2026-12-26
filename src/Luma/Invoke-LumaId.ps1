function Invoke-LumaId {
    $lines = dotnet run --no-build -- @args
    $code = $LASTEXITCODE
    $lines | Out-Host
    if ($code -ne 0) 
    { 
        throw "Luma exited with code $code, inspect the output above." 
    }
    foreach ($line in $lines) {
        if ($line -match '^(?:Created (?:Participant|Conversation|Message)|REPLY ID\s*:)\s+(\w+)') {
            return $Matches[1]
        }
    }
    throw 'No ID found. Check the list command before creating another record.'
}