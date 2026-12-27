<#
.SYNOPSIS
Runs three checkout regression scenarios against the running local ShopHub stack.
.DESCRIPTION
Use a dedicated local stack. Payment and Inventory are temporarily paused.
The script disables its test account afterward and leaves the simulated orders
for inspection. It does not reset any data.
#>
[CmdletBinding()]
param(
    [ValidateRange(160, 600)]
    [int]$RecoveryTimeoutSeconds = 480,
    [switch]$VerifyReview,
    [switch]$VerifyPhaseRecovery
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

function Invoke-Compose {
    & docker compose @args
    if ($LASTEXITCODE -ne 0) {
        throw "Docker Compose command failed: $($args[0])."
    }
}

function Wait-For {
    param([string]$Description, [scriptblock]$Condition, [int]$Seconds = 45)

    $timer = [Diagnostics.Stopwatch]::StartNew()
    while ($timer.Elapsed.TotalSeconds -lt $Seconds) {
        if (& $Condition) { return }
        Start-Sleep -Seconds 2
    }
    throw "Timed out waiting for $Description."
}

function Test-RecoveryPublished {
    param([guid]$OrderId, [string]$Operation)

    $lines = Invoke-Compose logs --no-color --since 4m order
    $entry = $lines | Where-Object {
        $_.Contains('"Operation":"' + $Operation + '"') -and
        $_.Contains('"OrderId":"' + $OrderId + '"')
    } | Select-Object -First 1
    [bool]$entry
}

function Get-AdminHeaders {
    $token = Invoke-RestMethod "$keycloak/realms/master/protocol/openid-connect/token" -Method Post -Body @{
        grant_type = 'password'
        client_id = 'admin-cli'
        username = $settings.KEYCLOAK_ADMIN_USERNAME
        password = $settings.KEYCLOAK_ADMIN_PASSWORD
    }
    @{ Authorization = "Bearer $($token.access_token)" }
}

function Get-CustomerHeaders {
    $token = Invoke-RestMethod "$keycloak/realms/shophub/protocol/openid-connect/token" -Method Post -Body @{
        grant_type = 'password'; client_id = 'shophub-cli'; username = $testUser; password = $testPassword
    }
    @{ Authorization = "Bearer $($token.access_token)" }
}

function New-CheckoutBody {
    param([guid]$CheckoutId, [string]$PaymentOutcome)

    @{
        checkoutId = $CheckoutId
        expectedItems = @(
            foreach ($item in (Invoke-RestMethod "$store/api/basket" -Headers $customerHeaders).items) {
                $shown = $catalog.items | Where-Object { $_.id -eq $item.productId }
                @{ productId = $item.productId; quantity = $item.quantity; unitPrice = $shown.price }
            }
        )
        paymentOutcome = $PaymentOutcome
        shippingAddress = @{
            fullName = 'Checkout Regression Test'
            street = 'Test Street 1'
            city = 'Sarajevo'
            postalCode = '71000'
            country = 'Bosnia and Herzegovina'
            phoneNumber = '+38761000000'
        }
    } | ConvertTo-Json -Depth 4 -Compress
}

function Start-Checkout {
    param([guid]$CheckoutId, [string]$PaymentOutcome = 'Success')

    $content = [System.Net.Http.StringContent]::new(
        (New-CheckoutBody $CheckoutId $PaymentOutcome), [Text.Encoding]::UTF8, 'application/json')
    $client.PostAsync("$store/api/orders", $content)
}

function Read-Checkout {
    param([System.Threading.Tasks.Task]$Request)

    $response = $Request.GetAwaiter().GetResult()
    try {
        [pscustomobject]@{
            StatusCode = [int]$response.StatusCode
            Body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
            CorrelationId = $response.Headers.GetValues('X-Correlation-Id') | Select-Object -First 1
        }
    } finally {
        $response.Dispose()
    }
}

function Assert-Confirmed {
    param([guid]$OrderId, [int]$ExpectedOrders, [string[]]$ExpectedProductIds = @($product.id))

    Wait-For "order $OrderId and basket finalization" {
        $order = Invoke-RestMethod "$store/api/orders/$OrderId" -Headers $customerHeaders
        $basket = Invoke-RestMethod "$store/api/basket" -Headers $customerHeaders
        $order.status -eq 'Confirmed' -and @($basket.items).Count -eq 0
    }

    $order = Invoke-RestMethod "$store/api/orders/$OrderId" -Headers $customerHeaders
    $payment = Invoke-RestMethod "$store/api/payments/order/$OrderId" -Headers $customerHeaders
    $history = Invoke-RestMethod "$store/api/orders" -Headers $customerHeaders
    $matchingItems = @($order.items | Where-Object {
        $_.productId -in $ExpectedProductIds -and $_.quantity -eq 1
    })
    if ($order.items.Count -ne $ExpectedProductIds.Count -or
        $matchingItems.Count -ne $ExpectedProductIds.Count -or $payment.status -ne 'Succeeded' -or
        $payment.amount -ne $order.totalAmount -or $payment.currency -ne $order.currency -or
        $history.totalCount -ne $ExpectedOrders) {
        throw "Unexpected items, payment or order count for $OrderId."
    }
}

function Add-TestItem {
    param([string]$ProductId = $product.id)

    $body = @{ productId = $ProductId; quantity = 1 } | ConvertTo-Json
    Invoke-RestMethod "$store/api/basket/items" -Method Post -Headers $customerHeaders `
        -ContentType 'application/json' -Body $body | Out-Null
}

$client = $null
$userId = $null
$paymentPaused = $false
$inventoryPaused = $false
Push-Location $root
try {
    if (-not (Test-Path .env)) { throw 'Create .env and start the local Docker Compose stack first.' }
    $running = Invoke-Compose ps --status running --services
    $required = @('frontend', 'gateway', 'keycloak', 'sqlserver', 'rabbitmq',
        'catalog', 'basket', 'inventory', 'order', 'payment')
    $missing = @($required | Where-Object { $_ -notin $running })
    if ($missing.Count) { throw "Start the local services before testing: $($missing -join ', ')." }

    $settings = Get-Content .env -Raw | ConvertFrom-StringData
    $frontendPort = if ($settings.FRONTEND_PORT) { $settings.FRONTEND_PORT } else { 3000 }
    $keycloakPort = if ($settings.KEYCLOAK_PORT) { $settings.KEYCLOAK_PORT } else { 8080 }
    $store = "http://localhost:$frontendPort"
    $keycloak = "http://localhost:$keycloakPort"
    $realmAdmin = "$keycloak/admin/realms/shophub"

    $adminHeaders = Get-AdminHeaders
    $testUser = 'checkout-test-' + [guid]::NewGuid().ToString('N')
    $testPassword = 'Sh!9a' + [guid]::NewGuid().ToString('N')
    $userBody = @{
        username = $testUser
        firstName = 'Checkout'
        lastName = 'Regression'
        email = "$testUser@example.invalid"
        emailVerified = $true
        enabled = $true
        credentials = @(@{ type = 'password'; value = $testPassword; temporary = $false })
    } | ConvertTo-Json -Depth 4
    Invoke-RestMethod "$realmAdmin/users" -Method Post -Headers $adminHeaders `
        -ContentType 'application/json' -Body $userBody | Out-Null
    $userId = (Invoke-RestMethod "$realmAdmin/users?username=$testUser&exact=true" -Headers $adminHeaders)[0].id
    $role = Invoke-RestMethod "$realmAdmin/roles/Customer" -Headers $adminHeaders
    $roleBody = ConvertTo-Json -InputObject @(@{ id = $role.id; name = $role.name })
    Invoke-RestMethod "$realmAdmin/users/$userId/role-mappings/realm" -Method Post -Headers $adminHeaders `
        -ContentType 'application/json' -Body $roleBody | Out-Null

    $customerHeaders = Get-CustomerHeaders
    $client = [System.Net.Http.HttpClient]::new()
    $client.DefaultRequestHeaders.Authorization =
        [System.Net.Http.Headers.AuthenticationHeaderValue]::Parse($customerHeaders.Authorization)

    $catalog = Invoke-RestMethod "$store/api/products"
    $requiredStock = if ($VerifyPhaseRecovery) { 6 } else { 3 }
    if ($VerifyReview -and $VerifyPhaseRecovery) { $requiredStock += 6 }
    $product = $catalog.items | Where-Object {
        (Invoke-RestMethod "$store/api/inventory/availability/$($_.id)").availableQuantity -ge $requiredStock
    } | Select-Object -First 1
    if (-not $product.id) { throw "The first catalog page needs a product with at least $requiredStock available units." }
    $secondProduct = $catalog.items | Where-Object {
        $_.id -ne $product.id -and
        (Invoke-RestMethod "$store/api/inventory/availability/$($_.id)").availableQuantity -ge 1
    } | Select-Object -First 1
    if (-not $secondProduct.id) { throw 'The first catalog page needs a second available product for the batch lookup test.' }

    Add-TestItem
    Add-TestItem $secondProduct.id
    $normal = Read-Checkout (Start-Checkout ([guid]::NewGuid()))
    if ($normal.StatusCode -ne 201) { throw "Expected HTTP 201, got $($normal.StatusCode)." }
    Assert-Confirmed $normal.Body.id 1 @($product.id, $secondProduct.id)
    $catalogCalls = @(Invoke-Compose logs --no-color --since 2m catalog | Where-Object {
        $_.Contains('"EventType":"HttpRequestCompleted"') -and
        $_.Contains('"CorrelationId":"' + $normal.CorrelationId + '"')
    })
    if ($catalogCalls.Count -ne 1 -or
        -not $catalogCalls[0].Contains('"RequestPath":"/api/products/batch"')) {
        throw "Expected one Catalog batch call for the two-product checkout. Found $($catalogCalls.Count) Catalog requests."
    }
    Write-Host 'PASS: successful checkout with two products, payment and basket finalization.'

    Add-TestItem
    # Keep the basket revision available until both POSTs have completed.
    Invoke-Compose pause payment | Out-Null
    $paymentPaused = $true
    $first = Start-Checkout ([guid]::NewGuid())
    $second = Start-Checkout ([guid]::NewGuid())
    $parallel = @((Read-Checkout $first), (Read-Checkout $second))
    Invoke-Compose unpause payment | Out-Null
    $paymentPaused = $false
    $created = @($parallel | Where-Object StatusCode -eq 201)
    $duplicate = @($parallel | Where-Object StatusCode -eq 409)
    if ($created.Count -ne 1 -or $duplicate.Count -ne 1 -or
        $duplicate[0].Body.type -ne 'urn:shophub:checkout:basket-already-ordered' -or
        $duplicate[0].Body.orderId -ne $created[0].Body.id) {
        throw "Expected one HTTP 201 and one HTTP 409 pointing to the same order. Got: $($parallel.StatusCode -join ', ')."
    }
    Assert-Confirmed $created[0].Body.id 2
    Write-Host 'PASS: parallel checkout creates one order and links the duplicate to it.'

    Add-TestItem
    Invoke-Compose pause payment | Out-Null
    $paymentPaused = $true
    $recovery = Read-Checkout (Start-Checkout ([guid]::NewGuid()))
    if ($recovery.StatusCode -ne 201) { throw "Recovery checkout returned HTTP $($recovery.StatusCode)." }
    $recoveryId = [guid]$recovery.Body.id
    Wait-For 'stock reservation with payment paused' {
        (Invoke-RestMethod "$store/api/orders/$recoveryId" -Headers $customerHeaders).status -eq 'PaymentProcessing'
    }
    Invoke-Compose pause inventory | Out-Null
    $inventoryPaused = $true
    Invoke-Compose unpause payment | Out-Null
    $paymentPaused = $false
    Wait-For 'recorded payment and pending stock confirmation' {
        (Invoke-RestMethod "$store/api/orders/$recoveryId" -Headers $customerHeaders).status -eq 'PaymentSucceeded'
    }
    Write-Host 'Waiting for Order to retry stock confirmation while Inventory is paused.'
    Wait-For 'stock confirmation retry for the test order' {
        Test-RecoveryPublished $recoveryId 'stock confirmation'
    } $RecoveryTimeoutSeconds
    if ($VerifyReview) {
        $adminOrderUrl = "$store/api/admin/orders/$recoveryId"
        $adminRetryUrl = "$adminOrderUrl/retry-checkout/AwaitingStockCommit"
        $getShopAdminHeaders = {
            $token = Invoke-RestMethod "$keycloak/realms/shophub/protocol/openid-connect/token" -Method Post -Body @{
                grant_type = 'password'; client_id = 'shophub-cli'; username = 'admin.demo'
                password = $settings.KEYCLOAK_DEMO_ADMIN_PASSWORD
            }
            @{ Authorization = "Bearer $($token.access_token)" }
        }
        $shopAdminHeaders = & $getShopAdminHeaders
        Wait-For 'automatic retry limit and Needs review' {
            try {
                $details = Invoke-RestMethod $adminOrderUrl -Headers $shopAdminHeaders
            } catch {
                if ([int]$_.Exception.Response.StatusCode -ne 401) { throw }
                $script:shopAdminHeaders = & $getShopAdminHeaders
                $details = Invoke-RestMethod $adminOrderUrl -Headers $shopAdminHeaders
            }
            $details.checkoutRecovery.needsReview
        } $RecoveryTimeoutSeconds

        $shopAdminHeaders = & $getShopAdminHeaders
        $details = Invoke-RestMethod $adminOrderUrl -Headers $shopAdminHeaders
        $metadata = $details.checkoutRecovery
        if ($metadata.automaticAttempts -ne $metadata.maxAutomaticAttempts -or
            -not $metadata.lastAttemptAt -or -not $metadata.needsReview) {
            throw 'Expected retry count, last attempt time and Needs review after exhaustion.'
        }
        $reviewList = Invoke-RestMethod "$store/api/admin/orders?status=NeedsReview" -Headers $shopAdminHeaders
        if (-not ($reviewList.items | Where-Object { $_.id -eq $recoveryId -and $_.needsReview })) {
            throw 'Expected the stalled order in the Needs review list.'
        }

        $customerHeaders = Get-CustomerHeaders
        try {
            Invoke-WebRequest -UseBasicParsing $adminRetryUrl -Method Post -Headers $customerHeaders | Out-Null
            throw 'Customer unexpectedly accessed the retry endpoint.'
        } catch {
            if ([int]$_.Exception.Response.StatusCode -ne 403) { throw }
        }

        $response = Invoke-WebRequest -UseBasicParsing $adminRetryUrl -Method Post -Headers $shopAdminHeaders
        if ($response.StatusCode -ne 202) { throw 'Admin retry did not return HTTP 202.' }
        $afterRetry = (Invoke-RestMethod $adminOrderUrl -Headers $shopAdminHeaders).checkoutRecovery
        if ($afterRetry.automaticAttempts -ne $metadata.automaticAttempts -or
            [DateTimeOffset]$afterRetry.lastAttemptAt -le [DateTimeOffset]$metadata.lastAttemptAt) {
            throw 'Manual retry should update the last attempt time without resetting the automatic limit.'
        }
        try {
            Invoke-WebRequest -UseBasicParsing $adminRetryUrl -Method Post -Headers $shopAdminHeaders | Out-Null
            throw 'Immediate admin retry unexpectedly succeeded.'
        } catch {
            if ([int]$_.Exception.Response.StatusCode -ne 409) { throw }
        }
        Write-Host 'PASS: retry limit reached, customer denied, admin retry queued, repeated retry blocked.'
    }
    Invoke-Compose unpause inventory | Out-Null
    $inventoryPaused = $false
    $customerHeaders = Get-CustomerHeaders
    Assert-Confirmed $recoveryId 3

    $query = "SET NOCOUNT ON; SELECT COUNT(*) FROM PaymentDb.dbo.Payments WHERE OrderId='$recoveryId';"
    $paymentCount = $query | docker compose exec -T sqlserver sh -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -h -1 -W'
    if ($LASTEXITCODE -ne 0 -or ($paymentCount -join '').Trim() -ne '1') {
        throw "Expected exactly one successful stored payment for $recoveryId."
    }
    Write-Host 'PASS: Order retries stock confirmation and the checkout finishes with one payment.'

    if ($VerifyPhaseRecovery) {
        $client.DefaultRequestHeaders.Authorization =
            [System.Net.Http.Headers.AuthenticationHeaderValue]::Parse($customerHeaders.Authorization)
        Add-TestItem
        Invoke-Compose pause payment | Out-Null
        $paymentPaused = $true
        $missingPayment = Read-Checkout (Start-Checkout ([guid]::NewGuid()))
        if ($missingPayment.StatusCode -ne 201) { throw 'Payment recovery checkout was rejected.' }
        $paymentOrderId = [guid]$missingPayment.Body.id
        Wait-For 'payment reconciliation retry' {
            Test-RecoveryPublished $paymentOrderId 'payment reconciliation'
        } $RecoveryTimeoutSeconds
        Invoke-Compose unpause payment | Out-Null
        $paymentPaused = $false
        $customerHeaders = Get-CustomerHeaders
        Assert-Confirmed $paymentOrderId 4
        Wait-For 'Payment publishing the original and retry results' {
            $lines = Invoke-Compose logs --no-color --since 4m payment
            @($lines | Where-Object {
                $_.Contains("$paymentOrderId") -and $_.Contains('Payment result published with status')
            }).Count -ge 2
        }
        $query = @"
SET NOCOUNT ON;
SELECT COUNT(*) FROM PaymentDb.dbo.Payments p
JOIN PaymentDb.dbo.SimulatedProviderTransactions t ON t.PaymentId = p.Id
WHERE p.OrderId = '$paymentOrderId' AND t.TransactionReference = p.TransactionReference;
"@
        $charges = $query | docker compose exec -T sqlserver sh -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -h -1 -W'
        if ($LASTEXITCODE -ne 0 -or ($charges -join '').Trim() -ne '1') {
            throw 'Expected one matching provider transaction for the recovered payment.'
        }
        Write-Host 'PASS: payment recovery publishes both results with one recorded charge.'

        $client.DefaultRequestHeaders.Authorization =
            [System.Net.Http.Headers.AuthenticationHeaderValue]::Parse($customerHeaders.Authorization)
        $availabilityUrl = "$store/api/inventory/availability/$($product.id)"
        $availableBefore = (Invoke-RestMethod $availabilityUrl).availableQuantity
        Add-TestItem
        Invoke-Compose pause inventory | Out-Null
        $inventoryPaused = $true
        $reservation = Read-Checkout (Start-Checkout ([guid]::NewGuid()))
        if ($reservation.StatusCode -ne 201) { throw 'Stock reservation recovery checkout was rejected.' }
        $reservationOrderId = [guid]$reservation.Body.id
        Wait-For 'stock reservation retry' {
            Test-RecoveryPublished $reservationOrderId 'stock reservation'
        } $RecoveryTimeoutSeconds
        Invoke-Compose unpause inventory | Out-Null
        $inventoryPaused = $false
        $customerHeaders = Get-CustomerHeaders
        Assert-Confirmed $reservationOrderId 5
        Wait-For 'Inventory ignoring the repeated reservation' {
            $lines = Invoke-Compose logs --no-color --since 4m inventory
            [bool]($lines | Select-String -SimpleMatch "Duplicate stock reservation ignored. OrderId: $reservationOrderId")
        }
        if ((Invoke-RestMethod $availabilityUrl).availableQuantity -ne ($availableBefore - 1)) {
            throw 'Expected repeated reservation commands to use exactly one unit.'
        }
        Write-Host 'PASS: stock reservation recovery confirms the order and consumes one unit.'

        $client.DefaultRequestHeaders.Authorization =
            [System.Net.Http.Headers.AuthenticationHeaderValue]::Parse($customerHeaders.Authorization)
        $availableBefore = (Invoke-RestMethod $availabilityUrl).availableQuantity
        Add-TestItem
        Invoke-Compose pause payment | Out-Null
        $paymentPaused = $true
        $release = Read-Checkout (Start-Checkout ([guid]::NewGuid()) 'Failure')
        if ($release.StatusCode -ne 201) { throw 'Stock release recovery checkout was rejected.' }
        $releaseOrderId = [guid]$release.Body.id
        Wait-For 'stock reservation before payment failure' {
            (Invoke-RestMethod "$store/api/orders/$releaseOrderId" -Headers $customerHeaders).status -eq 'PaymentProcessing'
        }
        Invoke-Compose pause inventory | Out-Null
        $inventoryPaused = $true
        Invoke-Compose unpause payment | Out-Null
        $paymentPaused = $false
        Wait-For 'stock release retry after failed payment' {
            Test-RecoveryPublished $releaseOrderId 'stock release'
        } $RecoveryTimeoutSeconds
        Invoke-Compose unpause inventory | Out-Null
        $inventoryPaused = $false
        $customerHeaders = Get-CustomerHeaders
        Wait-For 'cancelled order after stock release' {
            (Invoke-RestMethod "$store/api/orders/$releaseOrderId" -Headers $customerHeaders).status -eq 'Cancelled'
        }
        $payment = Invoke-RestMethod "$store/api/payments/order/$releaseOrderId" -Headers $customerHeaders
        $availableAfter = (Invoke-RestMethod $availabilityUrl).availableQuantity
        if ($payment.status -ne 'Failed' -or $availableAfter -ne $availableBefore) {
            throw 'Expected failed payment and exactly the original available stock.'
        }
        Write-Host 'PASS: stock release recovery cancels the order and restores stock exactly once.'
    }

    if ($VerifyReview -and $VerifyPhaseRecovery) {
        $customerHeaders = Get-CustomerHeaders
        $client.DefaultRequestHeaders.Authorization =
            [System.Net.Http.Headers.AuthenticationHeaderValue]::Parse($customerHeaders.Authorization)
        Invoke-RestMethod "$store/api/basket" -Method Delete -Headers $customerHeaders | Out-Null
        $before = (Invoke-RestMethod $availabilityUrl).availableQuantity
        Invoke-Compose stop payment | Out-Null
        $paymentStopped = $true
        $ids = @()
        foreach ($quantity in 1..3) {
            Add-TestItem
            $placed = Read-Checkout (Start-Checkout ([guid]::NewGuid()))
            if ($placed.StatusCode -ne 201) { throw "Basket revision $quantity rejected: $($placed.StatusCode)" }
            $ids += [guid]$placed.Body.id
            $duplicate = Read-Checkout (Start-Checkout ([guid]::NewGuid()))
            if ($duplicate.StatusCode -ne 409 -or $duplicate.Body.orderId -ne $placed.Body.id) {
                throw 'Unchanged basket did not resolve to its pending order.'
            }
        }
        $adminBase = "$store/api/admin/orders"
        Write-Host 'Waiting for three independent payment reviews with Payment stopped.'
        Wait-For 'three payment reviews' {
            $headers = & $getShopAdminHeaders
            foreach ($id in $ids) {
                $review = (Invoke-RestMethod "$adminBase/$id" -Headers $headers).checkoutRecovery
                if ($review.phase -ne 'AwaitingPayment' -or -not $review.needsReview -or
                    $review.automaticAttempts -ne $review.maxAutomaticAttempts) { return $false }
            }
            return $true
        } $RecoveryTimeoutSeconds

        Invoke-Compose start payment | Out-Null
        $paymentStopped = $false
        Wait-For 'expired messages consumed by Payment' {
            $lines = Invoke-Compose logs --no-color --since 3m payment
            foreach ($id in $ids) {
                if (-not ($lines | Where-Object { $_.Contains("$id") -and $_.Contains('Skipped expired charge permission') })) {
                    return $false
                }
            }
            return $true
        } 90
        function Get-RecordedPayments {
            $query = "SET NOCOUNT ON; SELECT COUNT(*) FROM PaymentDb.dbo.Payments WHERE OrderId IN ('$($ids[0])','$($ids[1])','$($ids[2])');"
            $rows = $query | docker compose exec -T sqlserver sh -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -h -1 -W'
            if ($LASTEXITCODE) { throw 'Payment verification failed.' }
            ($rows -join '').Trim()
        }
        if ((Get-RecordedPayments) -ne '0') { throw 'Restart created an unauthorized payment.' }
        $headers = & $getShopAdminHeaders
        $selected = $ids[1]
        Invoke-RestMethod "$adminBase/$selected/retry-checkout/AwaitingPayment" -Method Post -Headers $headers | Out-Null
        Wait-For 'selected payment confirmation' {
            (Invoke-RestMethod "$adminBase/$selected" -Headers $headers).status -eq 'Confirmed'
        }
        if ((Get-RecordedPayments) -ne '1') { throw 'Only the selected order may have a payment.' }
        foreach ($id in $ids[0,2]) {
            $details = Invoke-RestMethod "$adminBase/$id" -Headers $headers
            if (-not $details.checkoutRecovery.needsReview) { throw 'Other order left review.' }
            Invoke-RestMethod "$adminBase/$id/cancel?phase=AwaitingPayment" -Method Post -Headers $headers | Out-Null
            Wait-For 'unselected order cancellation' {
                (Invoke-RestMethod "$adminBase/$id" -Headers $headers).status -eq 'Cancelled'
            }
        }
        $customerHeaders = Get-CustomerHeaders
        Wait-For 'exact basket and stock deductions' {
            $basket = Invoke-RestMethod "$store/api/basket" -Headers $customerHeaders
            $basket.items.Count -eq 1 -and $basket.items[0].quantity -eq 1 -and
                (Invoke-RestMethod $availabilityUrl).availableQuantity -eq ($before - 2)
        }
        Write-Host 'PASS: three basket revisions, no charge on restart, one admin retry and two cancellations.'
    }
} finally {
    if ($paymentStopped) { & docker compose start payment | Out-Null }
    if ($inventoryPaused) { & docker compose unpause inventory | Out-Null }
    if ($paymentPaused) { & docker compose unpause payment | Out-Null }
    if ($client) { $client.Dispose() }
    try {
        if ($userId) {
            Invoke-RestMethod "$realmAdmin/users/$userId" -Method Put -Headers (Get-AdminHeaders) `
                -ContentType 'application/json' -Body '{"enabled":false}' | Out-Null
        }
    } finally {
        Pop-Location
    }
}
