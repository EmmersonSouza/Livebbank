#!/bin/bash
#==============================================================================
# Build and Deploy Script for VPS
# Builds Docker image locally and deploys to K3s
#
# Usage: bash build-and-deploy-vps.sh
#==============================================================================

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

echo -e "${BLUE}"
echo "═══════════════════════════════════════════════════════"
echo "   Livebbank API - Build and Deploy"
echo "═══════════════════════════════════════════════════════"
echo -e "${NC}"
echo ""

# Set KUBECONFIG for K3s
export KUBECONFIG=/root/.kube/config
if [ ! -f "$KUBECONFIG" ]; then
    export KUBECONFIG=/etc/rancher/k3s/k3s.yaml
fi

NAMESPACE="livebbank"
IMAGE_NAME="livebbank-api"
IMAGE_TAG="latest"

#==============================================================================
# Step 1: Build Docker Image
#==============================================================================
echo -e "${BLUE}🐳 Step 1: Building Docker image...${NC}"

SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
PROJECT_ROOT="$SCRIPT_DIR/.."

cd "$PROJECT_ROOT"

if [ ! -f "Livebbank.API/Dockerfile" ]; then
    echo -e "${RED}❌ Dockerfile not found at: Livebbank.API/Dockerfile${NC}"
    exit 1
fi

echo -e "${YELLOW}Building image: ${IMAGE_NAME}:${IMAGE_TAG}${NC}"
docker build -t ${IMAGE_NAME}:${IMAGE_TAG} -f Livebbank.API/Dockerfile .

echo -e "${GREEN}✅ Docker image built successfully${NC}"
echo ""

#==============================================================================
# Step 2: Import Image to K3s
#==============================================================================
echo -e "${BLUE}📦 Step 2: Importing image to K3s...${NC}"

docker save ${IMAGE_NAME}:${IMAGE_TAG} | k3s ctr images import -

echo -e "${GREEN}✅ Image imported to K3s${NC}"
echo ""

#==============================================================================
# Step 3: Update Deployment
#==============================================================================
echo -e "${BLUE}🔄 Step 3: Updating Kubernetes deployment...${NC}"

# Check if deployment exists
if kubectl get deployment livebbank-api -n $NAMESPACE &>/dev/null; then
    echo -e "${YELLOW}Restarting existing deployment...${NC}"
    kubectl rollout restart deployment/livebbank-api -n $NAMESPACE
    
    echo -e "${YELLOW}⏳ Waiting for rollout to complete...${NC}"
    kubectl rollout status deployment/livebbank-api -n $NAMESPACE --timeout=300s
    
    echo -e "${GREEN}✅ Deployment updated successfully${NC}"
else
    echo -e "${YELLOW}Deployment doesn't exist. Run deploy-to-vps.sh first.${NC}"
    exit 1
fi

echo ""

#==============================================================================
# Step 4: Verify Deployment
#==============================================================================
echo -e "${BLUE}✅ Step 4: Verifying deployment...${NC}"

echo ""
echo -e "${YELLOW}📦 Pods:${NC}"
kubectl get pods -n $NAMESPACE

echo ""
echo -e "${YELLOW}🔄 Services:${NC}"
kubectl get svc -n $NAMESPACE

echo ""

# Get external IP
EXTERNAL_IP=$(curl -s ifconfig.me 2>/dev/null || echo "YOUR_VPS_IP")

echo -e "${GREEN}"
echo "═══════════════════════════════════════════════════════"
echo "   ✅ Build and Deploy Complete!"
echo "═══════════════════════════════════════════════════════"
echo -e "${NC}"
echo ""
echo -e "${BLUE}🌐 Access URLs:${NC}"
echo ""
echo -e "  Swagger UI:  ${GREEN}http://$EXTERNAL_IP:30800/swagger${NC}"
echo -e "  Health:      ${GREEN}http://$EXTERNAL_IP:30800/health${NC}"
echo -e "  API Base:    ${GREEN}http://$EXTERNAL_IP:30800/api${NC}"
echo ""
echo -e "${BLUE}💡 Useful Commands:${NC}"
echo ""
echo "  View logs:    kubectl logs -f deployment/livebbank-api -n $NAMESPACE"
echo "  View pods:    kubectl get pods -n $NAMESPACE"
echo "  Rebuild:      ./scripts/build-and-deploy-vps.sh"
echo ""
