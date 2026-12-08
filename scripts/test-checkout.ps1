[CmdletBinding()]
param(
    [ValidateRange(160, 600)]
    [int]$RecoveryTimeoutSeconds = 480,
    [switch]$VerifyReview,
    [switch]$VerifyPhaseRecovery
)

$ErrorActionPreference = 'Stop'
$suite = Join-Path (Split-Path -Parent $PSScriptRoot) 'tests/ShopHub.Checkout.EndToEndTests/test-checkout.ps1'
& $suite @PSBoundParameters
