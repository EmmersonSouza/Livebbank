#!/bin/bash
#==============================================================================
# Livebbank Deploy to VPS Script
# Automated deployment after setup-vps.sh
#
# This script:
# - Checks cluster health
# - Deploys all Kubernetes resources
# - Verifies deployment
# - Shows access URLs
#
# Usage: bash deploy-to-vps.sh
#==============================================================================

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

# Configuration
NAMESPACE="livebbank"
IMAGE_REGISTRY="ghcr.io"
IMAGE_NAME="livebbank"
IMAGE_TAG="latest"

# Set KUBECONFIG for K3s
export KUBECONFIG=/root/.kube/config
# Fallback to K3s default if not found
if [ ! -f "$KUBECONFIG" ]; then
    export KUBECONFIG=/etc/rancher/k3s/k3s.yaml
fi

# Banner
echo -e "${BLUE}"
echo "═══════════════════════════════════════════════════════"
echo "   Livebbank API - Automated Deployment"
echo "   Deploying to Kubernetes"
echo "═══════════════════════════════════════════════════════"
echo -e "${NC}"
echo ""

#==============================================================================
# Step 1: Verify Prerequisites
#==============================================================================
echo -e "${BLUE}🔍 Step 1: Verifying prerequisites...${NC}"

# Check if kubectl is installed
if ! command -v kubectl &> /dev/null; then
    echo -e "${RED}❌ kubectl not found. Please run setup-vps.sh first.${NC}"
    exit 1
fi

# Check if cluster is accessible
if ! kubectl cluster-info &> /dev/null; then
    echo -e "${RED}❌ Cannot connect to Kubernetes cluster.${NC}"
    echo -e "${YELLOW}💡 Tip: Make sure K3s is running: systemctl status k3s${NC}"
    exit 1
fi

echo -e "${GREEN}✅ kubectl configured${NC}"
echo -e "${GREEN}✅ Cluster accessible${NC}"

# Check if namespace exists
if kubectl get namespace $NAMESPACE &> /dev/null; then
    echo -e "${GREEN}✅ Namespace '$NAMESPACE' exists${NC}"
else
    echo -e "${YELLOW}⚠️  Namespace '$NAMESPACE' not found, creating...${NC}"
    kubectl create namespace $NAMESPACE
    echo -e "${GREEN}✅ Namespace created${NC}"
fi

echo ""

#==============================================================================
# Step 2: Build Docker Image
#==============================================================================
echo -e "${BLUE}🐳 Step 2: Building Docker image...${NC}"

SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
PROJECT_ROOT="$SCRIPT_DIR/.."
K8S_DIR="$PROJECT_ROOT/k8s"

cd "$PROJECT_ROOT"

# Check if image exists
if docker images | grep -q "livebbank-api.*latest"; then
    echo -e "${YELLOW}⚠️  Image already exists, skipping build...${NC}"
    echo -e "${YELLOW}💡 To rebuild, run: docker rmi livebbank-api:latest${NC}"
else
    echo -e "${YELLOW}Building livebbank-api:latest...${NC}"
    docker build -t livebbank-api:latest -f Livebbank.API/Dockerfile .
    
    echo -e "${YELLOW}Importing to K3s...${NC}"
    docker save livebbank-api:latest | k3s ctr images import -
    
    echo -e "${GREEN}✅ Docker image built and imported${NC}"
fi

echo ""

#==============================================================================
# Step 3: Locate Kubernetes Manifests
#==============================================================================
echo -e "${BLUE}📂 Step 3: Locating Kubernetes manifests...${NC}"

if [ ! -d "$K8S_DIR" ]; then
    echo -e "${RED}❌ Kubernetes manifests not found at: $K8S_DIR${NC}"
    exit 1
fi

echo -e "${GREEN}✅ Found manifests at: $K8S_DIR${NC}"
echo ""

#==============================================================================
# Step 4: Deploy Secrets and ConfigMaps
#==============================================================================
echo -e "${BLUE}🔐 Step 4: Deploying Secrets and ConfigMaps...${NC}"

kubectl apply -f "$K8S_DIR/secret.yaml" -n $NAMESPACE
kubectl apply -f "$K8S_DIR/configmap.yaml" -n $NAMESPACE

echo -e "${GREEN}✅ Secrets and ConfigMaps deployed${NC}"
echo ""

#==============================================================================
# Step 5: Deploy PostgreSQL
#==============================================================================
echo -e "${BLUE}🗄️  Step 5: Deploying PostgreSQL...${NC}"

kubectl apply -f "$K8S_DIR/postgres-pvc.yaml" -n $NAMESPACE
kubectl apply -f "$K8S_DIR/postgres-deployment.yaml" -n $NAMESPACE
kubectl apply -f "$K8S_DIR/postgres-service.yaml" -n $NAMESPACE

echo -e "${YELLOW}⏳ Waiting for PostgreSQL to be ready...${NC}"
kubectl wait --for=condition=ready pod -l app=postgres -n $NAMESPACE --timeout=300s

echo -e "${GREEN}✅ PostgreSQL deployed and ready${NC}"
echo ""

#==============================================================================
# Step 6: Deploy API
#==============================================================================
echo -e "${BLUE}🚀 Step 6: Deploying Livebbank API...${NC}"

kubectl apply -f "$K8S_DIR/api-deployment.yaml" -n $NAMESPACE
kubectl apply -f "$K8S_DIR/api-service.yaml" -n $NAMESPACE
kubectl apply -f "$K8S_DIR/hpa.yaml" -n $NAMESPACE

echo -e "${YELLOW}⏳ Waiting for API to be ready...${NC}"
kubectl wait --for=condition=ready pod -l app=livebbank-api -n $NAMESPACE --timeout=300s

echo -e "${GREEN}✅ API deployed and ready${NC}"
echo ""

#==============================================================================
# Step 7: Deploy Ingress
#==============================================================================
echo -e "${BLUE}🌐 Step 7: Deploying Ingress...${NC}"

if [ -f "$K8S_DIR/ingress.yaml" ]; then
    kubectl apply -f "$K8S_DIR/ingress.yaml" -n $NAMESPACE
    echo -e "${GREEN}✅ Ingress deployed${NC}"
else
    echo -e "${YELLOW}⚠️  Ingress manifest not found, skipping...${NC}"
fi

echo ""

#==============================================================================
# Step 8: Verify Deployment
#==============================================================================
echo -e "${BLUE}✅ Step 8: Verifying deployment...${NC}"

echo ""
echo -e "${YELLOW}📦 Pods:${NC}"
kubectl get pods -n $NAMESPACE

echo ""
echo -e "${YELLOW}🔄 Services:${NC}"
kubectl get svc -n $NAMESPACE

echo ""
echo -e "${YELLOW}🌐 Ingress:${NC}"
kubectl get ingress -n $NAMESPACE 2>/dev/null || echo "No ingress configured"

echo ""

#==============================================================================
# Step 9: Run Health Check
#==============================================================================
echo -e "${BLUE}🩺 Step 9: Running health checks...${NC}"

# Get service external IP or NodePort
SERVICE_TYPE=$(kubectl get svc livebbank-api-service -n $NAMESPACE -o jsonpath='{.spec.type}')

if [ "$SERVICE_TYPE" = "LoadBalancer" ]; then
    EXTERNAL_IP=$(kubectl get svc livebbank-api-service -n $NAMESPACE -o jsonpath='{.status.loadBalancer.ingress[0].ip}')
elif [ "$SERVICE_TYPE" = "NodePort" ]; then
    NODE_IP=$(kubectl get nodes -o jsonpath='{.items[0].status.addresses[0].address}')
    NODE_PORT=$(kubectl get svc livebbank-api-service -n $NAMESPACE -o jsonpath='{.spec.ports[0].nodePort}')
    EXTERNAL_IP="$NODE_IP:$NODE_PORT"
else
    # ClusterIP - use port-forward
    echo -e "${YELLOW}⚠️  Service is ClusterIP, testing internally...${NC}"
    kubectl port-forward -n $NAMESPACE svc/livebbank-api-service 8080:80 &
    PF_PID=$!
    sleep 3
    EXTERNAL_IP="localhost:8080"
fi

echo -e "${YELLOW}Testing health endpoint...${NC}"
if curl -f -s http://$EXTERNAL_IP/health > /dev/null 2>&1; then
    echo -e "${GREEN}✅ Health check passed!${NC}"
else
    echo -e "${YELLOW}⚠️  Health check pending (API may still be starting)${NC}"
fi

# Kill port-forward if we started it
if [ ! -z "$PF_PID" ]; then
    kill $PF_PID 2>/dev/null || true
fi

echo ""

#==============================================================================
# Step 10: Display Access Information
#==============================================================================
echo -e "${GREEN}"
echo "═══════════════════════════════════════════════════════"
echo "   ✅ Deployment Complete!"
echo "═══════════════════════════════════════════════════════"
echo -e "${NC}"
echo ""

# Get external IP
EXTERNAL_IP=$(curl -s ifconfig.me 2>/dev/null || echo "YOUR_VPS_IP")

echo -e "${BLUE}🌐 Access URLs:${NC}"
echo ""
echo -e "  Swagger UI:  ${GREEN}http://$EXTERNAL_IP:30800/swagger${NC}"
echo -e "  Health:      ${GREEN}http://$EXTERNAL_IP:30800/health${NC}"
echo -e "  API Base:    ${GREEN}http://$EXTERNAL_IP:30800/api${NC}"
echo ""

echo -e "${BLUE}📊 Deployment Status:${NC}"
echo ""
kubectl get all -n $NAMESPACE
echo ""

echo -e "${BLUE}💡 Useful Commands:${NC}"
echo ""
echo "  View logs:       kubectl logs -f deployment/livebbank-api -n $NAMESPACE"
echo "  View pods:       kubectl get pods -n $NAMESPACE"
echo "  Restart API:     kubectl rollout restart deployment/livebbank-api -n $NAMESPACE"
echo "  Scale API:       kubectl scale deployment livebbank-api --replicas=5 -n $NAMESPACE"
echo "  Delete all:      kubectl delete namespace $NAMESPACE"
echo ""

echo -e "${BLUE}🔧 Troubleshooting:${NC}"
echo ""
echo "  Describe pod:    kubectl describe pod POD_NAME -n $NAMESPACE"
echo "  Get events:      kubectl get events -n $NAMESPACE --sort-by='.lastTimestamp'"
echo "  Check logs:      kubectl logs -f POD_NAME -n $NAMESPACE"
echo ""

# Save deployment info
cat > /root/livebbank-deployment-info.txt <<EOF
Livebbank Deployment Information
Deployed: $(date)

Namespace: $NAMESPACE
External IP: $EXTERNAL_IP

Access URLs:
- Swagger: http://$EXTERNAL_IP:30800/swagger
- Health: http://$EXTERNAL_IP:30800/health
- API: http://$EXTERNAL_IP:30800/api

Deployment Status:
$(kubectl get all -n $NAMESPACE)

Useful Commands:
- kubectl logs -f deployment/livebbank-api -n $NAMESPACE
- kubectl get pods -n $NAMESPACE
- kubectl rollout restart deployment/livebbank-api -n $NAMESPACE
EOF

echo -e "${BLUE}ℹ️  Deployment info saved to: /root/livebbank-deployment-info.txt${NC}"
echo ""
echo -e "${GREEN}🎉 Your Livebbank API is now running on Kubernetes!${NC}"
echo ""
