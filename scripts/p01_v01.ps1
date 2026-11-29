param([string]$Base = "http://localhost:8080", [string]$Out = "C:\Projects\evidence-p01\v01")
New-Item -ItemType Directory -Force $Out | Out-Null
$results = New-Object System.Collections.ArrayList
function G($n) { "00000000-0000-0000-0000-{0:D12}" -f [long]$n }
function Call($m, $p, $u, $b) {
  $h = @{}
  if ($u) { $h["X-Dev-User"] = $u }
  try {
    if ($null -ne $b) { $r = Invoke-WebRequest -UseBasicParsing -Method $m -Uri "$Base$p" -Headers $h -ContentType "application/json" -Body ($b | ConvertTo-Json) }
    else { $r = Invoke-WebRequest -UseBasicParsing -Method $m -Uri "$Base$p" -Headers $h }
    [pscustomobject]@{ Status = [int]$r.StatusCode; Body = $r.Content }
  } catch {
    $resp = $_.Exception.Response
    $code = -1; $txt = ""
    if ($resp) { $code = [int]$resp.StatusCode; $sr = New-Object IO.StreamReader($resp.GetResponseStream()); $txt = $sr.ReadToEnd() }
    [pscustomobject]@{ Status = $code; Body = $txt }
  }
}
function Check($id, $desc, $expected, $observed) {
  $s = if ("$expected" -eq "$observed") { "PASS" } else { "FAIL" }
  $null = $results.Add([pscustomobject]@{ Check = $id; Description = $desc; Expected = "$expected"; Observed = "$observed"; Status = $s })
  Write-Host ("{0,-5} {1,-8} {2} (expected {3}, observed {4})" -f $s, $id, $desc, $expected, $observed)
}

$r = Call POST "/api/v1/dev/seed?reset=true" $null $null
Check "V01-1" "Seed SVC-A, SVC-B, customers, grants (clean DB)" 200 $r.Status

$r = Call POST "/api/v1/assets" $null @{ customerAccountId=(G 11); siteId=(G 111); externalTag="AHU-17"; equipmentType="AHU" }
Check "V01-2a" "No identity -> 401" 401 $r.Status

$r = Call POST "/api/v1/assets" "coord-a" @{ customerAccountId=(G 11); siteId=(G 111); externalTag="AHU-17"; equipmentType="AHU"; serial="SN-001"; reason="registered" }
Check "V01-2b" "Create AHU-17 under customer 1 (SVC-A coordinator)" 201 $r.Status
$a1 = ($r.Body | ConvertFrom-Json).id

$r = Call POST "/api/v1/assets" "coord-a" @{ customerAccountId=(G 11); siteId=(G 111); externalTag="AHU-17"; equipmentType="AHU" }
Check "V01-2c" "Same tag twice under the same customer -> 409" 409 $r.Status

$r = Call POST "/api/v1/assets" "coord-a" @{ customerAccountId=(G 12); siteId=(G 121); externalTag="AHU-17"; equipmentType="AHU"; serial="SN-002" }
Check "V01-2d" "Same tag under a different customer namespace -> 201" 201 $r.Status
$a2 = ($r.Body | ConvertFrom-Json).id

$r = Call POST "/api/v1/assets" "admin-b" @{ customerAccountId=(G 21); siteId=(G 211); externalTag="AHU-17"; equipmentType="AHU" }
Check "V01-2e" "Same tag in another tenant (SVC-B) -> 201" 201 $r.Status

$r = Call POST "/api/v1/assets/$a1/move" "coord-a" @{ siteId=(G 112); reason="relocated to block 2"; expectedVersion=1 }
Check "V01-2f" "Scoped move to another site of the same customer -> 200" 200 $r.Status

$r = Call POST "/api/v1/assets/$a1/move" "coord-a" @{ siteId=(G 111); reason="stale attempt"; expectedVersion=1 }
Check "V01-2g" "Move with stale version -> 409" 409 $r.Status

$r = Call GET "/api/v1/assets/$a1" "admin-b" $null
Check "V01-3a" "Foreign tenant admin reads SVC-A asset by ID -> 404" 404 $r.Status
$r = Call POST "/api/v1/assets/$a1/move" "admin-b" @{ siteId=(G 211); reason="x"; expectedVersion=2 }
Check "V01-3b" "Foreign tenant admin moves SVC-A asset -> 404" 404 $r.Status
$r = Call POST "/api/v1/assets/$a1/retire" "admin-b" @{ reason="x"; expectedVersion=2 }
Check "V01-3c" "Foreign tenant admin retires SVC-A asset -> 404" 404 $r.Status
$r = Call GET "/api/v1/assets/$a1/history" "admin-b" $null
Check "V01-3d" "Foreign tenant admin reads SVC-A history -> 404" 404 $r.Status
$r = Call POST "/api/v1/assets" "admin-b" @{ customerAccountId=(G 11); siteId=(G 111); externalTag="HACK-1"; equipmentType="AHU" }
Check "V01-3e" "Foreign tenant creates asset in SVC-A site -> 404" 404 $r.Status
$r = Call GET "/api/v1/audit" "admin-b" $null
Check "V01-3f" "Foreign tenant audit read does not disclose SVC-A events" True ($r.Body -notmatch $a1)
$r = Call POST "/api/v1/grants/$(G 402)/revoke" "admin-b" @{ reason="x" }
Check "V01-3g" "Foreign tenant admin revokes SVC-A grant -> 404" 404 $r.Status

$r = Call GET "/api/v1/assets/$a1" "cust1-user" $null
Check "V01-4a" "Customer 1 user reads own customer asset -> 200" 200 $r.Status
$r = Call GET "/api/v1/assets/$a2" "cust1-user" $null
Check "V01-4b" "Customer 1 user reads customer 2 asset (same tenant) -> 404" 404 $r.Status
$r = Call POST "/api/v1/assets/$a1/move" "cust1-user" @{ siteId=(G 111); reason="x"; expectedVersion=2 }
Check "V01-4c" "Customer user cannot move assets -> 403" 403 $r.Status
$r = Call GET "/api/v1/audit" "cust1-user" $null
Check "V01-4d" "Customer user cannot read audit -> 403" 403 $r.Status

$r = Call GET "/api/v1/audit" "auditor-a" $null
Check "V01-5a" "Auditor reads audit -> 200" 200 $r.Status
$r = Call POST "/api/v1/assets/$a1/retire" "auditor-a" @{ reason="x"; expectedVersion=2 }
Check "V01-5b" "Auditor cannot retire assets -> 403" 403 $r.Status

$r = Call GET "/api/v1/assets/$a1" "revoked-user" $null
Check "V01-6a" "Revoked actor read -> 404" 404 $r.Status
$r = Call POST "/api/v1/assets/$a1/move" "revoked-user" @{ siteId=(G 111); reason="x"; expectedVersion=2 }
Check "V01-6b" "Revoked actor move -> 404" 404 $r.Status

$r = Call GET "/api/v1/assets/$a1" "coord-temp" $null
Check "V01-6c" "Granted actor (before revoke) read -> 200" 200 $r.Status
$r = Call POST "/api/v1/grants/$(G 407)/revoke" "admin-a" @{ reason="V01 revoke test" }
Check "V01-6d" "Tenant admin revokes grant -> 200" 200 $r.Status
$r = Call GET "/api/v1/assets/$a1" "coord-temp" $null
Check "V01-6e" "Same actor after revoke -> 404" 404 $r.Status

$r = Call POST "/api/v1/assets/$a1/retire" "coord-a" @{ reason="end of life"; expectedVersion=2 }
Check "V01-7a" "Scoped retire -> 200" 200 $r.Status
$r = Call GET "/api/v1/assets/$a1/history" "admin-a" $null
Check "V01-7b" "History readable after retire -> 200" 200 $r.Status
$h = $r.Body | ConvertFrom-Json
Check "V01-7c" "Location history retained (initial + move)" 2 @($h.locations).Count
Check "V01-7d" "Status history retained (active + retired)" 2 @($h.statuses).Count
$r = Call POST "/api/v1/assets/$a1/move" "coord-a" @{ siteId=(G 111); reason="x"; expectedVersion=3 }
Check "V01-7e" "Move of retired asset -> 409" 409 $r.Status

$r = Call GET "/api/v1/audit?entityId=$a1" "auditor-a" $null
Check "V01-8a" "Audit has asset.create" True ($r.Body -match "asset.create")
Check "V01-8b" "Audit has asset.move" True ($r.Body -match "asset.move")
Check "V01-8c" "Audit has asset.retire" True ($r.Body -match "asset.retire")

$results | Export-Csv -NoTypeInformation -Encoding utf8 (Join-Path $Out "v01-results.csv")
$results | Format-Table -AutoSize | Out-String -Width 250 | Out-File -Encoding utf8 (Join-Path $Out "v01-results.txt")
$fail = @($results | Where-Object Status -eq "FAIL").Count
Write-Host ("{0} checks, {1} failed. Saved to {2}" -f $results.Count, $fail, $Out)
