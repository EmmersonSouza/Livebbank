# 📚 Swagger UI Guide - Livebbank API

Complete guide to using Swagger UI for API testing and documentation.

## 🌐 Accessing Swagger

### Local Development
```
https://localhost:5001/swagger
http://localhost:5000/swagger
```

### Production/Staging
```
https://api.your-domain.com/swagger
```

## 🎯 What's Included

✅ **Interactive API Documentation**
- All endpoints documented
- Request/Response schemas
- Try it out feature
- Authentication support

✅ **Health Check Endpoints**
- `/health` - Overall health
- `/health/ready` - Readiness probe
- `/health/live` - Liveness probe

✅ **JWT Authentication**
- Built-in authentication UI
- Token management
- Automatic header injection

## 🔐 Authentication in Swagger

### Step 1: Get Your Token

#### Option A: Using Onboarding Endpoint (No Auth Required)
1. Expand `Client` section
2. Find `POST /api/client/onboard`
3. Click **Try it out**
4. Fill in the request body:
```json
{
  "agencyName": "Test Agency",
  "cnpj": "12345678901234",
  "email": "test@test.com",
  "phone": "11987654321",
  "cep": "01234567",
  "logradouro": "Test Street",
  "numero": "123",
  "bairro": "Centro",
  "cidade": "São Paulo",
  "uf": "SP"
}
```
5. Click **Execute**
6. Copy the `apiKey` from the response

#### Option B: Using Existing API Key
1. Expand `Client` section
2. Find `POST /api/client/auth/apikey`
3. Click **Try it out**
4. Enter your API Key:
```json
{
  "apiKey": "lbb_your_api_key_here"
}
```
5. Click **Execute**
6. Copy the `accessToken` from the response

### Step 2: Authorize in Swagger
1. Click the **🔓 Authorize** button (top right)
2. In the popup, enter: `Bearer YOUR_TOKEN_HERE`
   - Example: `Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...`
3. Click **Authorize**
4. Click **Close**
5. Now you can access all protected endpoints! 🎉

## 📝 Testing Endpoints

### 1. Public Endpoints (No Auth Required)

#### Onboard a New Agency
```yaml
Endpoint: POST /api/client/onboard
Auth: None
Steps:
  1. Click "Try it out"
  2. Fill in request body
  3. Click "Execute"
  4. Save the credentials returned!
```

#### Authenticate with API Key
```yaml
Endpoint: POST /api/client/auth/apikey
Auth: None
Steps:
  1. Click "Try it out"
  2. Enter your API Key
  3. Click "Execute"
  4. Copy the JWT token
```

### 2. Protected Endpoints (Require JWT)

⚠️ **Make sure you're authorized first!** (see Authentication section above)

#### List All Agencies
```yaml
Endpoint: GET /api/realstateagency
Auth: Required (JWT)
Steps:
  1. Authorize with JWT token
  2. Click "Try it out"
  3. Click "Execute"
```

#### Get Client by External ID
```yaml
Endpoint: GET /api/client/external/{externalId}
Auth: Required (JWT)
Steps:
  1. Authorize with JWT token
  2. Click "Try it out"
  3. Enter externalId (e.g., "wp_123")
  4. Click "Execute"
```

#### Request Credit Score Analysis
```yaml
Endpoint: POST /api/scoring/analise
Auth: Required (JWT)
Steps:
  1. Authorize with JWT token
  2. Click "Try it out"
  3. Fill in analysis request body
  4. Click "Execute"
```

## 🎨 Swagger UI Features

### Expand/Collapse Sections
- Click on any endpoint to expand
- Click again to collapse
- Use "Expand All" / "Collapse All" buttons

### Filter Endpoints
- Use the search box at top right
- Type endpoint name or tag
- Results filter in real-time

### Response Codes
Each endpoint shows possible responses:
- **200** - Success
- **400** - Bad Request
- **401** - Unauthorized
- **403** - Forbidden
- **404** - Not Found
- **409** - Conflict
- **500** - Server Error

### Schemas
- Click "Schemas" at bottom to view all data models
- See required fields and data types
- View nested object structures

### Request Duration
- Shows how long each request took
- Useful for performance testing

## 🧪 Testing Workflows

### Complete Onboarding Flow
```
1. POST /api/client/onboard
   → Get: clientId, clientSecret, apiKey

2. POST /api/client/auth/apikey
   → Send: apiKey
   → Get: JWT token

3. Authorize in Swagger
   → Enter: Bearer {token}

4. GET /api/client/external/{externalId}
   → Test multi-tenancy

5. POST /api/scoring/analise
   → Test protected endpoint
```

### WordPress Integration Test
```
1. Onboard with externalId = "wp_123"
2. Authenticate with apiKey
3. GET /api/client/external/wp_123
4. Verify agency data matches
```

## 💡 Tips & Tricks

### Copy as cURL
1. Execute any request
2. Scroll down to "Curl" section
3. Copy the command
4. Run in terminal

### Example Requests
- Each endpoint shows example request/response
- Click "Example Value" to auto-fill
- Modify as needed for your test

### Response Headers
- Click "Response headers" to see full headers
- Includes Content-Type, Date, etc.

### Schema Validation
- Red fields = Required
- Gray fields = Optional
- Hover for data type and description

## 🔧 Troubleshooting

### "401 Unauthorized" Error
**Problem:** Forgot to authorize or token expired

**Solution:**
1. Get a new token
2. Click **Authorize** button
3. Enter `Bearer {token}`
4. Try request again

### "403 Forbidden" Error
**Problem:** Token valid but lacks permissions

**Solution:**
- Check if endpoint requires specific agency
- Verify JWT contains correct agency_id

### "400 Bad Request" Error
**Problem:** Invalid request data

**Solution:**
1. Check required fields (marked in red)
2. Verify data types
3. Check example values
4. Review validation rules

### "CORS" Error in Browser
**Problem:** Cross-origin request blocked

**Solution:**
- Use Swagger UI (built-in)
- Or configure CORS in API

### Token Expired
**Problem:** JWT expired after 60 minutes

**Solution:**
1. Get new token from auth endpoint
2. Re-authorize in Swagger
3. Continue testing

## 📊 Health Checks

### Check API Status
```yaml
Endpoint: GET /health
Response: Healthy / Unhealthy
Use: Quick health check
```

### Readiness Probe
```yaml
Endpoint: GET /health/ready
Response: Ready / Not Ready
Use: Kubernetes readiness
```

### Liveness Probe
```yaml
Endpoint: GET /health/live
Response: Alive / Dead
Use: Kubernetes liveness
```

## 🎯 Common Scenarios

### Scenario 1: New Agency Registration
```
1. Open Swagger: https://localhost:5001/swagger
2. Find: POST /api/client/onboard
3. Try it out → Fill data → Execute
4. Save the credentials!
5. Test auth with the apiKey
```

### Scenario 2: Testing with Existing Credentials
```
1. Have: apiKey (lbb_...)
2. POST /api/client/auth/apikey → Get JWT
3. Authorize → Enter "Bearer {JWT}"
4. Test any protected endpoint
```

### Scenario 3: External ID Mapping
```
1. Onboard with externalId: "wp_456"
2. Authenticate → Get JWT
3. GET /api/client/external/wp_456
4. Verify correct agency returned
```

### Scenario 4: Multi-Tenant Testing
```
1. Create Agency A (get JWT-A)
2. Create Agency B (get JWT-B)
3. Authorize with JWT-A
4. Try to access Agency B's data
5. Should fail (403 Forbidden) ✅
```

## 📚 API Sections in Swagger

### 🔓 Client (Public)
- Onboarding
- Authentication

### 🔒 Client (Protected)
- Registration
- Credential Management
- Deactivation

### 🏢 RealStateAgency
- CRUD operations
- Search by CNPJ/UUID

### 📊 Scoring
- Credit analysis
- Plan selection
- Multi-tenant isolated

### 🔐 Auth
- Token generation
- JWT management

## 🚀 Next Steps

1. **Explore** all endpoints in Swagger
2. **Test** the onboarding flow
3. **Verify** authentication works
4. **Try** protected endpoints
5. **Check** multi-tenancy isolation

## 📖 Related Documentation

- **[API Endpoints Reference](./API_ENDPOINTS_REFERENCE.md)** - Complete endpoint list
- **[Quick Start Guide](./QUICK_START.md)** - Get started quickly
- **[Client Management](./CLIENT_MANAGEMENT.md)** - Detailed API docs

---

**Access Swagger:** `https://localhost:5001/swagger`  
**Status:** ✅ Fully Configured  
**Last Updated:** October 12, 2025
