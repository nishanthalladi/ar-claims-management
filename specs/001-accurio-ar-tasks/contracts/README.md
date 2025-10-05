# API Contracts

**Feature**: Accurio AR Tasks / Claims Management
**Date**: 2025-10-04
**OpenAPI Version**: 3.0.3

## Overview

This directory contains OpenAPI 3.0 specifications for all REST API endpoints. Each file represents a logical grouping of related endpoints.

## Contract Files

| File | Description | Priority |
|------|-------------|----------|
| `file-ingestion.yaml` | CSV/Excel upload and processing | Hackathon |
| `task-management.yaml` | Task CRUD, filters, bulk operations | Hackathon |
| `activity-logging.yaml` | Time tracking, comments, attachments | Hackathon |
| `escalations.yaml` | Escalate/de-escalate workflows | Hackathon |
| `dashboards.yaml` | Role-based metrics and KPIs | Hackathon |
| `admin.yaml` | Tenant, user, and rule management | Phase 2 |

## Base URL

```
https://{subdomain}.app.com/api
```

Where `{subdomain}` is the tenant's subdomain (e.g., `lincare.app.com`).

## Authentication

All endpoints require Bearer JWT token in `Authorization` header:

```
Authorization: Bearer <access_token>
```

Tokens obtained via `/auth/login` (SSO or local account).

## Common Response Codes

| Code | Meaning | Use Case |
|------|---------|----------|
| 200 | OK | Successful GET/PATCH |
| 201 | Created | Successful POST |
| 204 | No Content | Successful DELETE |
| 400 | Bad Request | Validation error (see `errors` array in response) |
| 401 | Unauthorized | Missing or invalid JWT token |
| 403 | Forbidden | User lacks permission for resource |
| 404 | Not Found | Resource doesn't exist or not in user's tenant |
| 409 | Conflict | Concurrent modification detected |
| 500 | Internal Server Error | Unhandled exception (logged for investigation) |

## Error Response Format

```json
{
  "type": "https://httpstatuses.com/400",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "ClaimLineId": ["The ClaimLineId field is required."],
    "BilledAmount": ["BilledAmount must be greater than 0."]
  },
  "traceId": "0HMVFE6B8N1J2:00000001"
}
```

## Testing

Contract tests verify request/response schemas using xUnit + FluentValidation:

```bash
cd backend/tests/AccurioAR.Api.Tests
dotnet test --filter Category=ContractTests
```

---

**Next**: See individual YAML files for endpoint details.
