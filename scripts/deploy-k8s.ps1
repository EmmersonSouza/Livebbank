# Deploy to Kubernetes Script
param(
    [Parameter(Mandatory=$false)]
    [ValidateSet('all', 'secrets', 'config', 'postgres', 'api', 'ingress')]
    [string]$Component = 'all',
    
    [Parameter(Mandatory=$false)]
    [string]$Namespace = 'livebbank',
    
    [switch]$DryRun,
    
    [switch]$Watch
)

$ErrorActionPreference = "Stop"

Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "    Livebbank API - Kubernetes Deployment Script" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# Variables
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$K8sPath = Join-Path $ProjectRoot "k8s"

# Check if kubectl is available
try {
    kubectl version --client --short | Out-Null
} catch {
    Write-Host "❌ kubectl not found! Please install kubectl first." -ForegroundColor Red
    exit 1
}

# Check if namespace exists
$namespaceExists = kubectl get namespace $Namespace -o name 2>$null

Write-Host "📦 Configuration:" -ForegroundColor Yellow
Write-Host "   Namespace: $Namespace" -ForegroundColor White
Write-Host "   Component: $Component" -ForegroundColor White
Write-Host "   Dry Run: $DryRun" -ForegroundColor White
Write-Host ""

# Dry run flag
$dryRunFlag = if ($DryRun) { "--dry-run=client" } else { "" }

function Deploy-Component {
    param(
        [string]$Name,
        [string[]]$Files
    )
    
    Write-Host "🚀 Deploying $Name..." -ForegroundColor Yellow
    
    foreach ($file in $Files) {
        $fullPath = Join-Path $K8sPath $file
        if (Test-Path $fullPath) {
            Write-Host "   Applying $file..." -ForegroundColor White
            if ($DryRun) {
                kubectl apply -f $fullPath --dry-run=client
            } else {
                kubectl apply -f $fullPath
            }
            
            if ($LASTEXITCODE -ne 0) {
                Write-Host "   ❌ Failed to apply $file" -ForegroundColor Red
                return $false
            }
        } else {
            Write-Host "   ⚠️  File not found: $file" -ForegroundColor Yellow
        }
    }
    
    Write-Host "   ✅ $Name deployed!" -ForegroundColor Green
    Write-Host ""
    return $true
}

# Deploy based on component selection
switch ($Component) {
    'all' {
        Write-Host "📦 Deploying all components..." -ForegroundColor Cyan
        Write-Host ""
        
        # 1. Namespace
        Deploy-Component "Namespace" @("namespace.yaml")
        
        # 2. Secrets & Config
        Deploy-Component "Secrets & ConfigMap" @("secret.yaml", "configmap.yaml")
        
        # 3. PostgreSQL
        Deploy-Component "PostgreSQL" @("postgres-pvc.yaml", "postgres-deployment.yaml", "postgres-service.yaml")
        
        if (-not $DryRun) {
            Write-Host "⏳ Waiting for PostgreSQL to be ready..." -ForegroundColor Yellow
            kubectl wait --for=condition=ready pod -l app=postgres -n $Namespace --timeout=300s
            Write-Host "   ✅ PostgreSQL is ready!" -ForegroundColor Green
            Write-Host ""
        }
        
        # 4. API
        Deploy-Component "API" @("api-deployment.yaml", "api-service.yaml", "hpa.yaml")
        
        # 5. Ingress
        Deploy-Component "Ingress" @("ingress.yaml")
    }
    
    'secrets' {
        Deploy-Component "Secrets & ConfigMap" @("secret.yaml", "configmap.yaml")
    }
    
    'config' {
        Deploy-Component "ConfigMap" @("configmap.yaml")
    }
    
    'postgres' {
        Deploy-Component "PostgreSQL" @("postgres-pvc.yaml", "postgres-deployment.yaml", "postgres-service.yaml")
    }
    
    'api' {
        Deploy-Component "API" @("api-deployment.yaml", "api-service.yaml", "hpa.yaml")
    }
    
    'ingress' {
        Deploy-Component "Ingress" @("ingress.yaml")
    }
}

if (-not $DryRun) {
    # Show deployment status
    Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "    📊 DEPLOYMENT STATUS" -ForegroundColor Yellow
    Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    
    Write-Host "📦 All Resources:" -ForegroundColor Yellow
    kubectl get all -n $Namespace
    Write-Host ""
    
    Write-Host "🔐 Secrets & ConfigMaps:" -ForegroundColor Yellow
    kubectl get secrets,configmaps -n $Namespace
    Write-Host ""
    
    Write-Host "🌐 Ingress:" -ForegroundColor Yellow
    kubectl get ingress -n $Namespace
    Write-Host ""
    
    # Watch if requested
    if ($Watch) {
        Write-Host "👀 Watching deployment status (Ctrl+C to exit)..." -ForegroundColor Cyan
        kubectl get pods -n $Namespace --watch
    }
    
    # Next steps
    Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "    🎯 NEXT STEPS" -ForegroundColor Yellow
    Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "1. Check pod status:" -ForegroundColor White
    Write-Host "   kubectl get pods -n $Namespace" -ForegroundColor Gray
    Write-Host ""
    Write-Host "2. View logs:" -ForegroundColor White
    Write-Host "   kubectl logs -f deployment/livebbank-api -n $Namespace" -ForegroundColor Gray
    Write-Host ""
    Write-Host "3. Port forward for testing:" -ForegroundColor White
    Write-Host "   kubectl port-forward -n $Namespace svc/livebbank-api-service 8080:80" -ForegroundColor Gray
    Write-Host ""
    Write-Host "4. Test the API:" -ForegroundColor White
    Write-Host "   curl http://localhost:8080/health" -ForegroundColor Gray
    Write-Host ""
} else {
    Write-Host "ℹ️  Dry run completed. No changes were made." -ForegroundColor Cyan
}
