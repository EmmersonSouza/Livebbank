#!/bin/bash
#==============================================================================
# Livebbank VPS Setup Script
# For AlmaLinux 8/9
# 
# This script installs:
# - Docker
# - Kubernetes (K3s)
# - kubectl
# - Required dependencies
#
# Usage: curl -sfL https://raw.githubusercontent.com/YOUR_REPO/main/scripts/setup-vps.sh | bash
# Or: bash setup-vps.sh
#==============================================================================

set -e  # Exit on error

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Banner
echo -e "${BLUE}"
echo "═══════════════════════════════════════════════════════"
echo "   Livebbank API - VPS Setup Script"
echo "   For AlmaLinux 8/9"
echo "═══════════════════════════════════════════════════════"
echo -e "${NC}"

# Check if running as root
if [ "$EUID" -ne 0 ]; then 
    echo -e "${RED}❌ Please run as root (sudo bash setup-vps.sh)${NC}"
    exit 1
fi

echo -e "${GREEN}✅ Running as root${NC}"
echo ""

#==============================================================================
# Step 1: Detect OS
#==============================================================================
echo -e "${BLUE}📋 Step 1: Detecting Operating System...${NC}"

if [ -f /etc/os-release ]; then
    . /etc/os-release
    OS=$NAME
    VER=$VERSION_ID
    echo -e "${GREEN}✅ Detected: $OS $VER${NC}"
else
    echo -e "${RED}❌ Cannot detect OS. /etc/os-release not found.${NC}"
    exit 1
fi

# Verify it's AlmaLinux
if [[ ! "$OS" =~ "AlmaLinux" ]]; then
    echo -e "${YELLOW}⚠️  Warning: This script is designed for AlmaLinux.${NC}"
    echo -e "${YELLOW}   Detected: $OS${NC}"
    read -p "Continue anyway? (y/n) " -n 1 -r
    echo
    if [[ ! $REPLY =~ ^[Yy]$ ]]; then
        exit 1
    fi
fi

echo ""

#==============================================================================
# Step 2: Update System
#==============================================================================
echo -e "${BLUE}📦 Step 2: Updating system packages...${NC}"

dnf update -y
dnf install -y epel-release
dnf install -y curl wget git nano htop net-tools firewalld

echo -e "${GREEN}✅ System updated${NC}"
echo ""

#==============================================================================
# Step 3: Install Docker
#==============================================================================
echo -e "${BLUE}🐳 Step 3: Installing Docker...${NC}"

# Check if Docker is already installed
if command -v docker &> /dev/null; then
    echo -e "${YELLOW}⚠️  Docker already installed${NC}"
    docker --version
else
    # Remove old versions
    dnf remove -y docker docker-client docker-client-latest docker-common \
        docker-latest docker-latest-logrotate docker-logrotate docker-engine

    # Install Docker
    dnf config-manager --add-repo https://download.docker.com/linux/centos/docker-ce.repo
    dnf install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin

    # Start and enable Docker
    systemctl start docker
    systemctl enable docker

    echo -e "${GREEN}✅ Docker installed successfully${NC}"
    docker --version
fi

echo ""

#==============================================================================
# Step 4: Install kubectl
#==============================================================================
echo -e "${BLUE}☸️  Step 4: Installing kubectl...${NC}"

if command -v kubectl &> /dev/null; then
    echo -e "${YELLOW}⚠️  kubectl already installed${NC}"
    kubectl version --client --short
else
    # Download kubectl
    KUBECTL_VERSION=$(curl -L -s https://dl.k8s.io/release/stable.txt)
    curl -LO "https://dl.k8s.io/release/${KUBECTL_VERSION}/bin/linux/amd64/kubectl"
    
    # Install kubectl
    chmod +x kubectl
    mv kubectl /usr/local/bin/
    
    echo -e "${GREEN}✅ kubectl installed successfully${NC}"
    kubectl version --client --short
fi

echo ""

#==============================================================================
# Step 5: Install K3s (Lightweight Kubernetes)
#==============================================================================
echo -e "${BLUE}🚀 Step 5: Installing K3s (Kubernetes)...${NC}"

if command -v k3s &> /dev/null; then
    echo -e "${YELLOW}⚠️  K3s already installed${NC}"
    k3s --version
else
    # Install K3s
    curl -sfL https://get.k3s.io | sh -
    
    # Wait for K3s to be ready
    echo -e "${YELLOW}⏳ Waiting for K3s to be ready...${NC}"
    sleep 10
    
    # Check K3s status
    systemctl status k3s --no-pager
    
    echo -e "${GREEN}✅ K3s installed successfully${NC}"
    k3s --version
fi

# Set up kubeconfig for kubectl
mkdir -p $HOME/.kube

# Copy kubeconfig if not already present or if K3s was just installed
if [ ! -f "$HOME/.kube/config" ] || [ ! -s "$HOME/.kube/config" ]; then
    cp /etc/rancher/k3s/k3s.yaml $HOME/.kube/config
    chmod 600 $HOME/.kube/config
    echo -e "${GREEN}✅ Kubeconfig created${NC}"
else
    echo -e "${YELLOW}⚠️  Kubeconfig already exists, skipping...${NC}"
fi

export KUBECONFIG=$HOME/.kube/config

# Add to bashrc
if ! grep -q "KUBECONFIG" $HOME/.bashrc; then
    echo "export KUBECONFIG=$HOME/.kube/config" >> $HOME/.bashrc
    echo -e "${GREEN}✅ Added KUBECONFIG to .bashrc${NC}"
fi

echo ""

#==============================================================================
# Step 6: Configure Firewall
#==============================================================================
echo -e "${BLUE}🔥 Step 6: Configuring Firewall...${NC}"

systemctl start firewalld
systemctl enable firewalld

# Open required ports
firewall-cmd --permanent --add-port=22/tcp      # SSH
firewall-cmd --permanent --add-port=6443/tcp    # K8s API
firewall-cmd --permanent --add-port=80/tcp      # HTTP
firewall-cmd --permanent --add-port=443/tcp     # HTTPS
firewall-cmd --permanent --add-port=10250/tcp   # Kubelet
firewall-cmd --permanent --add-port=30800/tcp   # API NodePort
firewall-cmd --reload

echo -e "${GREEN}✅ Firewall configured${NC}"
firewall-cmd --list-all

echo ""

#==============================================================================
# Step 7: Verify Installation
#==============================================================================
echo -e "${BLUE}🔍 Step 7: Verifying Installation...${NC}"

echo -e "${YELLOW}Docker:${NC}"
docker --version

echo -e "${YELLOW}kubectl:${NC}"
kubectl version --client --short

echo -e "${YELLOW}K3s:${NC}"
k3s --version

echo -e "${YELLOW}Kubernetes Nodes:${NC}"
kubectl get nodes

echo ""

#==============================================================================
# Step 8: Display Kubeconfig
#==============================================================================
echo -e "${BLUE}📝 Step 8: Kubeconfig for Remote Access${NC}"
echo ""
echo -e "${YELLOW}Copy the content below to your local PC's ~/.kube/config${NC}"
echo -e "${YELLOW}Replace 127.0.0.1 with your VPS IP address!${NC}"
echo ""
echo -e "${GREEN}═══════════════════════════════════════════════════════${NC}"
cat /etc/rancher/k3s/k3s.yaml
echo -e "${GREEN}═══════════════════════════════════════════════════════${NC}"
echo ""

#==============================================================================
# Step 9: Create Namespace
#==============================================================================
echo -e "${BLUE}📦 Step 9: Creating Livebbank namespace...${NC}"

# Wait for K3s to be fully ready
echo -e "${YELLOW}⏳ Waiting for Kubernetes to be ready...${NC}"
for i in {1..30}; do
    if kubectl get nodes &>/dev/null; then
        echo -e "${GREEN}✅ Kubernetes is ready${NC}"
        break
    fi
    if [ $i -eq 30 ]; then
        echo -e "${RED}❌ Timeout waiting for Kubernetes${NC}"
        exit 1
    fi
    sleep 2
done

kubectl create namespace livebbank --dry-run=client -o yaml | kubectl apply -f -

echo -e "${GREEN}✅ Namespace created${NC}"
echo ""

#==============================================================================
# Summary
#==============================================================================
echo -e "${GREEN}"
echo "═══════════════════════════════════════════════════════"
echo "   ✅ VPS Setup Complete!"
echo "═══════════════════════════════════════════════════════"
echo -e "${NC}"
echo ""
echo -e "${BLUE}📋 What was installed:${NC}"
echo "  ✅ Docker"
echo "  ✅ kubectl"
echo "  ✅ K3s (Kubernetes)"
echo "  ✅ Firewall configured"
echo "  ✅ Namespace 'livebbank' created"
echo ""
echo -e "${BLUE}🎯 Next Steps:${NC}"
echo ""
echo "1️⃣  On your local PC, configure kubectl:"
echo "   - Copy the kubeconfig shown above"
echo "   - Save to: ~/.kube/config"
echo "   - Replace 127.0.0.1 with: $(curl -s ifconfig.me)"
echo ""
echo "2️⃣  Test connection from your PC:"
echo "   kubectl get nodes"
echo ""
echo "3️⃣  Deploy Livebbank:"
echo "   cd /root/livebbank/scripts && ./deploy-to-vps.sh"
echo ""
echo -e "${BLUE}📊 Server Information:${NC}"
echo "  External IP: $(curl -s ifconfig.me)"
echo "  Internal IP: $(hostname -I | awk '{print $1}')"
echo "  Hostname: $(hostname)"
echo ""
echo -e "${BLUE}🔗 Access URLs (after deployment):${NC}"
echo "  Swagger: http://$(curl -s ifconfig.me):30800/swagger"
echo "  Health: http://$(curl -s ifconfig.me):30800/health"
echo "  API: http://$(curl -s ifconfig.me):30800/api"
echo ""
echo -e "${GREEN}🎉 VPS is ready for Kubernetes deployment!${NC}"
echo ""

# Save info to file
cat > /root/livebbank-setup-info.txt <<EOF
Livebbank VPS Setup Information
Generated: $(date)

External IP: $(curl -s ifconfig.me)
Internal IP: $(hostname -I | awk '{print $1}')
Hostname: $(hostname)

Installed Software:
- Docker: $(docker --version)
- kubectl: $(kubectl version --client --short 2>&1)
- K3s: $(k3s --version)

Kubeconfig location: /etc/rancher/k3s/k3s.yaml

Next steps:
1. Configure kubectl on local PC
2. Deploy Livebbank with: ./scripts/deploy-to-vps.sh
3. Access Swagger at: http://$(curl -s ifconfig.me):30800/swagger
EOF

echo -e "${BLUE}ℹ️  Setup info saved to: /root/livebbank-setup-info.txt${NC}"
echo ""
