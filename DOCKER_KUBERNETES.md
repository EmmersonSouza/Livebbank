# 🐳 Docker & Kubernetes - Quick Reference

Quick commands for Docker and Kubernetes deployment.

## 🐳 Docker Commands

### Build Image
```powershell
# Simple build
docker build -t livebbank-api:latest -f Livebbank.API/Dockerfile .

# Build with tag
docker build -t your-registry/livebbank-api:v1.0.0 -f Livebbank.API/Dockerfile .

# Build with specific platform
docker build --platform linux/amd64 -t livebbank-api:latest -f Livebbank.API/Dockerfile .
```

### Run Locally
```powershell
# Run with Docker Compose
cd Docker
docker-compose up -d

# Run API container only
docker run -d -p 8080:8080 `
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Database=livebbank_db;Username=livebbank;Password=xxx" `
  --name livebbank-api `
  livebbank-api:latest

# View logs
docker logs -f livebbank-api

# Stop container
docker stop livebbank-api
docker rm livebbank-api
```

### Push to Registry
```powershell
# Login to registry
docker login your-registry.com

# Tag image
docker tag livebbank-api:latest your-registry.com/livebbank-api:v1.0.0
docker tag livebbank-api:latest your-registry.com/livebbank-api:latest

# Push
docker push your-registry.com/livebbank-api:v1.0.0
docker push your-registry.com/livebbank-api:latest
```

### Using Build Script
```powershell
# Build and push (with tests)
.\scripts\build-and-push.ps1 `
  -Registry "your-registry.com" `
  -Version "v1.0.0"

# Build and push (skip tests)
.\scripts\build-and-push.ps1 `
  -Registry "your-registry.com" `
  -Version "v1.0.0" `
  -SkipTests
```

## ☸️ Kubernetes Commands

### Deploy Everything
```powershell
# Using deploy script
.\scripts\deploy-k8s.ps1 -Component all

# Using kubectl directly
kubectl apply -k k8s/

# Or apply each file
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/secret.yaml
kubectl apply -f k8s/configmap.yaml
kubectl apply -f k8s/postgres-pvc.yaml
kubectl apply -f k8s/postgres-deployment.yaml
kubectl apply -f k8s/postgres-service.yaml
kubectl apply -f k8s/api-deployment.yaml
kubectl apply -f k8s/api-service.yaml
kubectl apply -f k8s/hpa.yaml
kubectl apply -f k8s/ingress.yaml
```

### Deploy Specific Components
```powershell
# Deploy secrets only
.\scripts\deploy-k8s.ps1 -Component secrets

# Deploy API only
.\scripts\deploy-k8s.ps1 -Component api

# Deploy PostgreSQL only
.\scripts\deploy-k8s.ps1 -Component postgres

# Dry run (test without applying)
.\scripts\deploy-k8s.ps1 -Component all -DryRun
```

### Check Status
```powershell
# All resources
kubectl get all -n livebbank

# Pods
kubectl get pods -n livebbank
kubectl get pods -n livebbank --watch

# Services
kubectl get svc -n livebbank

# Deployments
kubectl get deployments -n livebbank

# Ingress
kubectl get ingress -n livebbank

# HPA
kubectl get hpa -n livebbank

# Events
kubectl get events -n livebbank --sort-by='.lastTimestamp'
```

### View Logs
```powershell
# API logs
kubectl logs -f deployment/livebbank-api -n livebbank

# PostgreSQL logs
kubectl logs -f deployment/postgres -n livebbank

# Specific pod
kubectl logs -f <pod-name> -n livebbank

# Previous container logs (if crashed)
kubectl logs <pod-name> -n livebbank --previous

# All pods with label
kubectl logs -f -l app=livebbank-api -n livebbank --all-containers=true
```

### Debug & Troubleshoot
```powershell
# Describe resources
kubectl describe pod <pod-name> -n livebbank
kubectl describe deployment livebbank-api -n livebbank
kubectl describe svc livebbank-api-service -n livebbank

# Execute command in pod
kubectl exec -it deployment/livebbank-api -n livebbank -- /bin/bash
kubectl exec -it deployment/postgres -n livebbank -- psql -U livebbank -d livebbank_db

# Port forward for local testing
kubectl port-forward -n livebbank svc/livebbank-api-service 8080:80
kubectl port-forward -n livebbank svc/postgres-service 5432:5432

# Get pod YAML
kubectl get pod <pod-name> -n livebbank -o yaml

# Top (resource usage)
kubectl top pods -n livebbank
kubectl top nodes
```

### Update Deployment
```powershell
# Update image version
kubectl set image deployment/livebbank-api api=your-registry.com/livebbank-api:v1.0.1 -n livebbank

# Watch rollout
kubectl rollout status deployment/livebbank-api -n livebbank

# Restart deployment (force redeploy)
kubectl rollout restart deployment/livebbank-api -n livebbank

# Rollback
kubectl rollout undo deployment/livebbank-api -n livebbank

# Rollback to specific revision
kubectl rollout undo deployment/livebbank-api --to-revision=2 -n livebbank

# View rollout history
kubectl rollout history deployment/livebbank-api -n livebbank
```

### Scale
```powershell
# Manual scale
kubectl scale deployment livebbank-api --replicas=5 -n livebbank

# Check HPA
kubectl get hpa -n livebbank
kubectl describe hpa livebbank-api-hpa -n livebbank
```

### Update Configuration
```powershell
# Edit secret
kubectl edit secret livebbank-secrets -n livebbank

# Edit configmap
kubectl edit configmap livebbank-config -n livebbank

# Apply updated config
kubectl apply -f k8s/secret.yaml
kubectl apply -f k8s/configmap.yaml

# Restart pods to pick up new config
kubectl rollout restart deployment/livebbank-api -n livebbank
kubectl rollout restart deployment/postgres -n livebbank
```

### Delete Resources
```powershell
# Delete specific deployment
kubectl delete deployment livebbank-api -n livebbank

# Delete service
kubectl delete service livebbank-api-service -n livebbank

# Delete everything in namespace
kubectl delete all --all -n livebbank

# Delete namespace (⚠️ CAUTION - deletes everything!)
kubectl delete namespace livebbank

# Using kustomize
kubectl delete -k k8s/
```

## 🔄 Complete Workflow

### 1. Initial Setup
```powershell
# 1. Build image
docker build -t your-registry.com/livebbank-api:v1.0.0 -f Livebbank.API/Dockerfile .

# 2. Push to registry
docker push your-registry.com/livebbank-api:v1.0.0

# 3. Update k8s/api-deployment.yaml with new image

# 4. Deploy to Kubernetes
.\scripts\deploy-k8s.ps1 -Component all

# 5. Check status
kubectl get all -n livebbank

# 6. View logs
kubectl logs -f deployment/livebbank-api -n livebbank
```

### 2. Update Application
```powershell
# 1. Make code changes

# 2. Build new version
.\scripts\build-and-push.ps1 -Registry "your-registry.com" -Version "v1.0.1"

# 3. Update deployment
kubectl set image deployment/livebbank-api api=your-registry.com/livebbank-api:v1.0.1 -n livebbank

# 4. Watch rollout
kubectl rollout status deployment/livebbank-api -n livebbank

# 5. Verify
kubectl get pods -n livebbank
curl https://api.your-domain.com/health
```

### 3. Rollback if Issues
```powershell
# 1. Rollback deployment
kubectl rollout undo deployment/livebbank-api -n livebbank

# 2. Check status
kubectl rollout status deployment/livebbank-api -n livebbank

# 3. Verify
kubectl get pods -n livebbank
```

## 📊 Monitoring Commands

```powershell
# Resource usage
kubectl top pods -n livebbank --sort-by=memory
kubectl top nodes

# HPA status
kubectl get hpa -n livebbank --watch

# Events
kubectl get events -n livebbank --watch

# Cluster info
kubectl cluster-info
kubectl get nodes

# Namespaces
kubectl get namespaces
```

## 🔐 Security Commands

```powershell
# View secrets (without decoding)
kubectl get secrets -n livebbank

# Decode secret
kubectl get secret livebbank-secrets -n livebbank -o jsonpath='{.data.postgres-password}' | base64 -d

# Create secret from literal
kubectl create secret generic my-secret --from-literal=password=mypassword -n livebbank

# Create secret from file
kubectl create secret generic my-secret --from-file=./secret-file -n livebbank
```

## 🧹 Cleanup Commands

```powershell
# Remove old replica sets
kubectl delete replicaset $(kubectl get replicaset -n livebbank -o jsonpath='{.items[?(@.spec.replicas==0)].metadata.name}') -n livebbank

# Remove completed pods
kubectl delete pods --field-selector=status.phase==Succeeded -n livebbank
kubectl delete pods --field-selector=status.phase==Failed -n livebbank

# Clean up Docker images
docker image prune -a
docker system prune -a --volumes
```

## 📚 Useful Aliases

Add to PowerShell profile:
```powershell
# Kubernetes aliases
function k { kubectl $args }
function kgp { kubectl get pods -n livebbank $args }
function kgd { kubectl get deployments -n livebbank $args }
function kgs { kubectl get services -n livebbank $args }
function kl { kubectl logs -f $args -n livebbank }
function kd { kubectl describe $args -n livebbank }
function ke { kubectl exec -it $args -n livebbank }

# Docker aliases
function dps { docker ps $args }
function dl { docker logs -f $args }
function dex { docker exec -it $args /bin/bash }
```

## 🔗 Related Documentation

- **[Full Kubernetes Guide](./KUBERNETES_DEPLOYMENT.md)** - Complete deployment documentation
- **[Quick Start](./QUICK_START.md)** - Get started quickly
- **[Docker Compose](./Docker/docker-compose.yml)** - Local development setup

---

**Last Updated:** October 12, 2025  
**Status:** ✅ Ready for Use
