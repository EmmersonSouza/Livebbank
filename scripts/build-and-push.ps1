# Build and Push Docker Image Script
param(
    [Parameter(Mandatory=$true)]
    [string]$Registry,
    
    [Parameter(Mandatory=$true)]
    [string]$Version,
    
    [string]$ImageName = "livebbank-api",
    
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"

Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "    Livebbank API - Docker Build & Push Script" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# Variables
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$FullImageName = "$Registry/$ImageName"

Write-Host "📦 Configuration:" -ForegroundColor Yellow
Write-Host "   Registry: $Registry" -ForegroundColor White
Write-Host "   Image Name: $ImageName" -ForegroundColor White
Write-Host "   Version: $Version" -ForegroundColor White
Write-Host "   Full Image: $FullImageName:$Version" -ForegroundColor Green
Write-Host ""

# Step 1: Run Tests (unless skipped)
if (-not $SkipTests) {
    Write-Host "🧪 Step 1: Running Tests..." -ForegroundColor Yellow
    Push-Location $ProjectRoot
    dotnet test FiancaAluguel.Test\FiancaAluguel.Test.csproj --filter "Category=Unit" --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ Tests failed! Aborting build." -ForegroundColor Red
        Pop-Location
        exit 1
    }
    Write-Host "✅ Tests passed!" -ForegroundColor Green
    Pop-Location
    Write-Host ""
} else {
    Write-Host "⏭️  Skipping tests..." -ForegroundColor Yellow
    Write-Host ""
}

# Step 2: Build Docker Image
Write-Host "🔨 Step 2: Building Docker Image..." -ForegroundColor Yellow
Push-Location $ProjectRoot

docker build -t "$FullImageName:$Version" -t "$FullImageName:latest" -f Livebbank.API/Dockerfile .

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Docker build failed!" -ForegroundColor Red
    Pop-Location
    exit 1
}

Write-Host "✅ Docker image built successfully!" -ForegroundColor Green
Pop-Location
Write-Host ""

# Step 3: Tag Image
Write-Host "🏷️  Step 3: Tagging Image..." -ForegroundColor Yellow
Write-Host "   Tags: $Version, latest" -ForegroundColor White
Write-Host ""

# Step 4: Push to Registry
Write-Host "📤 Step 4: Pushing to Registry..." -ForegroundColor Yellow
Write-Host "   Pushing $FullImageName:$Version..." -ForegroundColor White
docker push "$FullImageName:$Version"

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Docker push failed for version tag!" -ForegroundColor Red
    exit 1
}

Write-Host "   Pushing $FullImageName:latest..." -ForegroundColor White
docker push "$FullImageName:latest"

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Docker push failed for latest tag!" -ForegroundColor Red
    exit 1
}

Write-Host "✅ Images pushed successfully!" -ForegroundColor Green
Write-Host ""

# Step 5: Summary
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "    ✅ BUILD & PUSH COMPLETE" -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""
Write-Host "📦 Images pushed:" -ForegroundColor Yellow
Write-Host "   • $FullImageName:$Version" -ForegroundColor White
Write-Host "   • $FullImageName:latest" -ForegroundColor White
Write-Host ""
Write-Host "🚀 Next steps:" -ForegroundColor Yellow
Write-Host "   1. Update k8s/api-deployment.yaml with new image" -ForegroundColor White
Write-Host "   2. Run: kubectl apply -k k8s/" -ForegroundColor White
Write-Host "   3. Monitor: kubectl rollout status deployment/livebbank-api -n livebbank" -ForegroundColor White
Write-Host ""
