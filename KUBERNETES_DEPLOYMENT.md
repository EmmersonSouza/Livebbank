# 🚀 Kubernetes Deployment Guide - Livebbank API

Complete guide to deploy Livebbank API on Kubernetes.

## 📋 Prerequisites

- Kubernetes cluster (v1.25+)
- kubectl configured
- Docker for building images
- Nginx Ingress Controller (or another ingress)
- Optional: Helm, cert-manager for SSL

## 🏗️ Architecture Overview

```
┌──────────────────────────────────────────────────────────────┐
│                      Kubernetes Cluster                       │
│                                                               │
│  ┌────────────────────────────────────────────────────────┐  │
│  │                    Namespace: livebbank                 │  │
│  │                                                         │  │
│  │  ┌──────────────┐         ┌─────────────────────────┐ │  │
│  │  │   Ingress    │────────▶│  livebbank-api-service  │ │  │
│  │  │ (HTTPS/TLS)  │         │      (ClusterIP)        │ │  │
│  │  └──────────────┘         └────────────┬────────────┘ │  │
│  │                                        │               │  │
│  │                           ┌────────────▼────────────┐ │  │
│  │                           │  livebbank-api (Pods)   │ │  │
│  │                           │   Replicas: 3-10        │ │  │
│  │                           │   (HPA Enabled)         │ │  │
│  │                           └────────────┬────────────┘ │  │
│  │                                        │               │  │
│  │                           ┌────────────▼────────────┐ │  │
│  │                           │   postgres-service      │ │  │
│  │                           │     (ClusterIP)         │ │  │
│  │                           └────────────┬────────────┘ │  │
│  │                                        │               │  │
│  │                           ┌────────────▼────────────┐ │  │
│  │                           │  PostgreSQL Pod         │ │  │
│  │                           │  (StatefulSet)          │ │  │
│  │                           │  + PersistentVolume     │ │  │
│  │                           └─────────────────────────┘ │  │
│  └─────────────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────────────────┘
```

## 📦 Step 1: Build Docker Image

### 1.1 Build the Image
```bash
# From project root
cd c:\Users\Emmerson Souza\Desktop\Repos\Livebbank

# Build the Docker image
docker build -t livebbank-api:latest -f Livebbank.API/Dockerfile .

# Verify the image
docker images | grep livebbank-api
```

### 1.2 Tag for Registry
```bash
# Replace with your registry
docker tag livebbank-api:latest your-registry.com/livebbank-api:latest
docker tag livebbank-api:latest your-registry.com/livebbank-api:v1.0.0
```

### 1.3 Push to Registry
```bash
# Login to your registry
docker login your-registry.com

# Push images
docker push your-registry.com/livebbank-api:latest
docker push your-registry.com/livebbank-api:v1.0.0
```

## 🔧 Step 2: Configure Kubernetes Files

### 2.1 Update Image Reference
Edit `k8s/api-deployment.yaml`:
```yaml
spec:
  template:
    spec:
      containers:
      - name: api
        image: your-registry.com/livebbank-api:v1.0.0  # Update this
```

### 2.2 Update Ingress Domain
Edit `k8s/ingress.yaml`:
```yaml
spec:
  rules:
  - host: api.your-domain.com  # Replace with your domain
```

### 2.3 Update Secrets (IMPORTANT!)
Edit `k8s/secret.yaml`:
```yaml
stringData:
  postgres-password: "YOUR_SECURE_PASSWORD_HERE"  # Change this!
  jwt-secret-key: "YOUR_SECURE_JWT_SECRET_HERE"   # Change this!
```

⚠️ **Security Best Practice:** Use sealed secrets or external secret management in production!

## 🚀 Step 3: Deploy to Kubernetes

### Option A: Deploy with kubectl

```bash
# Create namespace
kubectl apply -f k8s/namespace.yaml

# Deploy secrets and config
kubectl apply -f k8s/secret.yaml
kubectl apply -f k8s/configmap.yaml

# Deploy PostgreSQL
kubectl apply -f k8s/postgres-pvc.yaml
kubectl apply -f k8s/postgres-deployment.yaml
kubectl apply -f k8s/postgres-service.yaml

# Wait for PostgreSQL to be ready
kubectl wait --for=condition=ready pod -l app=postgres -n livebbank --timeout=300s

# Deploy API
kubectl apply -f k8s/api-deployment.yaml
kubectl apply -f k8s/api-service.yaml
kubectl apply -f k8s/hpa.yaml

# Deploy Ingress
kubectl apply -f k8s/ingress.yaml

# Check deployment status
kubectl get all -n livebbank
```

### Option B: Deploy with Kustomize

```bash
# Deploy everything at once
kubectl apply -k k8s/

# Check status
kubectl get all -n livebbank
```

## 📊 Step 4: Verify Deployment

### 4.1 Check Pods
```bash
# List all pods
kubectl get pods -n livebbank

# Expected output:
# NAME                              READY   STATUS    RESTARTS   AGE
# livebbank-api-xxx-yyy             1/1     Running   0          2m
# livebbank-api-xxx-zzz             1/1     Running   0          2m
# livebbank-api-xxx-www             1/1     Running   0          2m
# postgres-xxx-yyy                  1/1     Running   0          3m
```

### 4.2 Check Services
```bash
kubectl get svc -n livebbank

# Expected output:
# NAME                      TYPE        CLUSTER-IP      EXTERNAL-IP   PORT(S)
# livebbank-api-service     ClusterIP   10.96.xxx.xxx   <none>        80/TCP
# postgres-service          ClusterIP   10.96.xxx.xxx   <none>        5432/TCP
```

### 4.3 Check Ingress
```bash
kubectl get ingress -n livebbank

# Get ingress details
kubectl describe ingress livebbank-ingress -n livebbank
```

### 4.4 View Logs
```bash
# API logs
kubectl logs -f deployment/livebbank-api -n livebbank

# PostgreSQL logs
kubectl logs -f deployment/postgres -n livebbank

# Logs from specific pod
kubectl logs -f <pod-name> -n livebbank
```

## 🔍 Step 5: Test the Deployment

### 5.1 Port Forward (for testing)
```bash
# Forward API port
kubectl port-forward -n livebbank svc/livebbank-api-service 8080:80

# Test locally
curl http://localhost:8080/health
```

### 5.2 Test via Ingress
```bash
# Test health endpoint
curl https://api.your-domain.com/health

# Test onboarding endpoint
curl -k -X POST https://api.your-domain.com/api/client/onboard \
  -H "Content-Type: application/json" \
  -d '{
    "agencyName": "Test Agency",
    "cnpj": "12345678901234",
    "email": "test@test.com",
    "phone": "11987654321",
    "cep": "01234567",
    "logradouro": "Test Street",
    "numero": "123",
    "bairro": "Center",
    "cidade": "São Paulo",
    "uf": "SP"
  }'
```

### 5.3 Check Swagger UI
```bash
# Open in browser
https://api.your-domain.com/swagger
```

## 📈 Step 6: Monitor the Deployment

### 6.1 Check HPA Status
```bash
kubectl get hpa -n livebbank

# Watch autoscaling
kubectl get hpa -n livebbank --watch
```

### 6.2 Check Resource Usage
```bash
# Pod resource usage
kubectl top pods -n livebbank

# Node resource usage
kubectl top nodes
```

### 6.3 Check Events
```bash
# Recent events
kubectl get events -n livebbank --sort-by='.lastTimestamp'
```

## 🔄 Step 7: Update/Rollout

### 7.1 Update Image Version
```bash
# Build new version
docker build -t your-registry.com/livebbank-api:v1.0.1 -f Livebbank.API/Dockerfile .
docker push your-registry.com/livebbank-api:v1.0.1

# Update deployment
kubectl set image deployment/livebbank-api api=your-registry.com/livebbank-api:v1.0.1 -n livebbank

# Watch rollout
kubectl rollout status deployment/livebbank-api -n livebbank
```

### 7.2 Rollback if Needed
```bash
# Rollback to previous version
kubectl rollout undo deployment/livebbank-api -n livebbank

# Rollback to specific revision
kubectl rollout undo deployment/livebbank-api --to-revision=2 -n livebbank
```

### 7.3 Check Rollout History
```bash
kubectl rollout history deployment/livebbank-api -n livebbank
```

## 🗄️ Step 8: Database Migrations

### 8.1 Run Migrations (Method 1: Job)
Create `k8s/migration-job.yaml`:
```yaml
apiVersion: batch/v1
kind: Job
metadata:
  name: db-migration
  namespace: livebbank
spec:
  template:
    spec:
      containers:
      - name: migration
        image: your-registry.com/livebbank-api:latest
        command: ["dotnet", "ef", "database", "update"]
        env:
        - name: ConnectionStrings__DefaultConnection
          value: "Host=postgres-service;Port=5432;Database=livebbank_db;Username=livebbank;Password=xxx"
      restartPolicy: Never
  backoffLimit: 3
```

```bash
kubectl apply -f k8s/migration-job.yaml
kubectl logs -f job/db-migration -n livebbank
```

### 8.2 Run Migrations (Method 2: Init Container)
Add to `api-deployment.yaml`:
```yaml
spec:
  template:
    spec:
      initContainers:
      - name: migration
        image: your-registry.com/livebbank-api:latest
        command: ["dotnet", "ef", "database", "update"]
        env:
          # Same env vars as main container
```

### 8.3 Run Migrations (Method 3: Manual)
```bash
# Connect to a pod
kubectl exec -it deployment/livebbank-api -n livebbank -- /bin/bash

# Run migrations
dotnet ef database update
```

## 🛡️ Step 9: Security Hardening

### 9.1 Network Policies
Create `k8s/network-policy.yaml`:
```yaml
apiVersion: networking.k8s.io/v1
kind: NetworkPolicy
metadata:
  name: livebbank-network-policy
  namespace: livebbank
spec:
  podSelector:
    matchLabels:
      app: livebbank-api
  policyTypes:
  - Ingress
  - Egress
  ingress:
  - from:
    - namespaceSelector:
        matchLabels:
          name: ingress-nginx
    ports:
    - protocol: TCP
      port: 8080
  egress:
  - to:
    - podSelector:
        matchLabels:
          app: postgres
    ports:
    - protocol: TCP
      port: 5432
  - to:
    - namespaceSelector: {}
    ports:
    - protocol: TCP
      port: 53  # DNS
    - protocol: UDP
      port: 53
```

### 9.2 Pod Security Standards
```bash
# Label namespace with security standard
kubectl label namespace livebbank pod-security.kubernetes.io/enforce=restricted
kubectl label namespace livebbank pod-security.kubernetes.io/audit=restricted
kubectl label namespace livebbank pod-security.kubernetes.io/warn=restricted
```

### 9.3 Use Sealed Secrets (Recommended)
```bash
# Install sealed-secrets controller
kubectl apply -f https://github.com/bitnami-labs/sealed-secrets/releases/download/v0.24.0/controller.yaml

# Create sealed secret
kubeseal --format yaml < k8s/secret.yaml > k8s/sealed-secret.yaml
```

## 🔧 Step 10: Troubleshooting

### Common Issues

#### 10.1 Pods Not Starting
```bash
# Describe pod to see events
kubectl describe pod <pod-name> -n livebbank

# Check logs
kubectl logs <pod-name> -n livebbank

# Check previous logs (if crashed)
kubectl logs <pod-name> -n livebbank --previous
```

#### 10.2 Database Connection Issues
```bash
# Test PostgreSQL connection
kubectl exec -it deployment/postgres -n livebbank -- psql -U livebbank -d livebbank_db -c "SELECT version();"

# Check DNS resolution
kubectl exec -it deployment/livebbank-api -n livebbank -- nslookup postgres-service
```

#### 10.3 Image Pull Errors
```bash
# Check image pull secrets
kubectl get secrets -n livebbank

# Describe pod to see pull error details
kubectl describe pod <pod-name> -n livebbank
```

#### 10.4 Health Check Failures
```bash
# Test health endpoint from within pod
kubectl exec -it deployment/livebbank-api -n livebbank -- curl http://localhost:8080/health

# Check readiness/liveness probe config
kubectl describe deployment livebbank-api -n livebbank
```

## 🧹 Step 11: Cleanup

### Remove Specific Resources
```bash
# Delete deployment
kubectl delete deployment livebbank-api -n livebbank

# Delete service
kubectl delete service livebbank-api-service -n livebbank
```

### Remove Everything
```bash
# Delete entire namespace (⚠️ CAUTION!)
kubectl delete namespace livebbank

# Or delete with kustomize
kubectl delete -k k8s/
```

## 📚 Additional Resources

### Useful Commands
```bash
# Get all resources in namespace
kubectl get all -n livebbank

# Describe deployment
kubectl describe deployment livebbank-api -n livebbank

# Scale manually
kubectl scale deployment livebbank-api --replicas=5 -n livebbank

# Get pod YAML
kubectl get pod <pod-name> -n livebbank -o yaml

# Execute command in pod
kubectl exec -it <pod-name> -n livebbank -- /bin/bash

# Copy files to/from pod
kubectl cp <pod-name>:/path/to/file ./local-file -n livebbank
kubectl cp ./local-file <pod-name>:/path/to/file -n livebbank
```

### Monitoring with kubectl
```bash
# Watch pods
kubectl get pods -n livebbank --watch

# Stream logs from all pods
kubectl logs -f -l app=livebbank-api -n livebbank --all-containers=true

# Get pod metrics
kubectl top pod -n livebbank --sort-by=memory
```

## 🎯 Production Checklist

Before going to production:

- [ ] Use secure passwords in secrets
- [ ] Configure proper resource limits
- [ ] Set up monitoring (Prometheus/Grafana)
- [ ] Configure log aggregation (ELK/Loki)
- [ ] Enable SSL/TLS with valid certificates
- [ ] Configure backup for PostgreSQL
- [ ] Set up alerts for critical metrics
- [ ] Configure network policies
- [ ] Use pod security standards
- [ ] Set up CI/CD pipeline
- [ ] Configure horizontal and vertical autoscaling
- [ ] Test disaster recovery procedures
- [ ] Document runbooks for common issues
- [ ] Configure rate limiting in Ingress
- [ ] Set up health checks
- [ ] Configure graceful shutdown
- [ ] Test rolling updates
- [ ] Set up staging environment

## 🔗 Related Documentation

- [Dockerfile](../Livebbank.API/Dockerfile)
- [Docker Compose](../Docker/docker-compose.yml)
- [API Documentation](../API_ENDPOINTS_REFERENCE.md)
- [Quick Start Guide](../QUICK_START.md)

---

**Status:** ✅ Ready for Deployment  
**Kubernetes Version:** 1.25+  
**Last Updated:** October 12, 2025
