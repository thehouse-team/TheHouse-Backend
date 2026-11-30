variable "location" {
  description = "Azure region for the U2 Container Apps deployment."
  type        = string
  default     = "eastus2"
}

variable "resource_group_name" {
  description = "Resource group dedicated to TheHouse U2."
  type        = string
  default     = "rg-thehouse-u2"
}

variable "container_app_environment_name" {
  description = "Azure Container Apps environment name."
  type        = string
  default     = "cae-thehouse-u2"
}

variable "container_app_name" {
  description = "Azure Container App name."
  type        = string
  default     = "ca-thehouse-u2"
}

variable "image" {
  description = "Immutable OCI image reference. Digest is mandatory."
  type        = string

  default = "ghcr.io/thehouse-team/thehouse-backend@sha256:15f196af9c32fc843cf1723b4615f896668b0368b292e1246807ab0d03194775"

  validation {
    condition = startswith(
      var.image,
      "ghcr.io/thehouse-team/thehouse-backend@sha256:"
    )

    error_message = "image must use the immutable TheHouse GHCR sha256 digest."
  }
}

variable "service_version" {
  description = "Version reported by OpenTelemetry."
  type        = string
  default     = "sha-c6518862788407fe678c1a524ad4d4b764dc6a71"
}

variable "min_replicas" {
  description = "Minimum replicas during U2 evaluation."
  type        = number
  default     = 2

  validation {
    condition     = var.min_replicas >= 0 && var.min_replicas <= 10
    error_message = "min_replicas must be between 0 and 10."
  }
}

variable "max_replicas" {
  description = "Maximum replicas during U2 evaluation."
  type        = number
  default     = 2

  validation {
    condition     = var.max_replicas >= 1 && var.max_replicas <= 10
    error_message = "max_replicas must be between 1 and 10."
  }
}

variable "cpu" {
  description = "vCPU assigned to each replica."
  type        = number
  default     = 0.25

  validation {
    condition     = var.cpu == 0.25
    error_message = "U2 COST-001 requires 0.25 vCPU per replica."
  }
}

variable "memory" {
  description = "Memory assigned to each replica."
  type        = string
  default     = "0.5Gi"

  validation {
    condition     = var.memory == "0.5Gi"
    error_message = "U2 COST-001 requires 0.5Gi memory per replica."
  }
}

variable "evaluation_mode" {
  description = "Enforces exactly two replicas for the U2 evaluation."
  type        = bool
  default     = true
}

variable "log_analytics_workspace_name" {
  description = "Log Analytics workspace for persistent Container Apps logs."
  type        = string
  default     = "log-thehouse-u2"
}

variable "log_daily_quota_gb" {
  description = "Daily ingestion cap in GB. Keeps monthly ingestion inside the free 5 GB tier."
  type        = number
  default     = 0.1

  validation {
    condition     = var.log_daily_quota_gb > 0 && var.log_daily_quota_gb <= 0.16
    error_message = "log_daily_quota_gb must be greater than 0 and at most 0.16 (5 GB / 31 days)."
  }
}

variable "log_retention_in_days" {
  description = "Log retention in days."
  type        = number
  default     = 30

  validation {
    condition     = var.log_retention_in_days == 30
    error_message = "log_retention_in_days must stay at 30 days (M-BE-047)."
  }
}

variable "tags" {
  description = "Additional Azure tags."
  type        = map(string)
  default     = {}
}

# NV-09 (CD): identidad federada para GitHub Actions.
variable "cd_identity_name" {
  description = "User-assigned managed identity used by the CD workflow."
  type        = string
  default     = "id-thehouse-u2-deploy"
}

variable "github_repository" {
  description = "GitHub repository (owner/name) allowed to deploy through OIDC."
  type        = string
  default     = "thehouse-team/TheHouse-Backend"

  validation {
    condition     = can(regex("^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$", var.github_repository))
    error_message = "github_repository must be owner/name."
  }
}

variable "github_oidc_subject_prefix" {
  description = "Immutable GitHub OIDC subject prefix (repo:<owner>@<owner_id>/<repo>@<repo_id>), from GET /repos/{owner}/{repo}/actions/oidc/customization/sub."
  type        = string
  default     = "repo:thehouse-team@350926140/TheHouse-Backend@1441437464"

  validation {
    condition     = can(regex("^repo:[A-Za-z0-9-]+@[0-9]+/[A-Za-z0-9._-]+@[0-9]+$", var.github_oidc_subject_prefix))
    error_message = "github_oidc_subject_prefix must use the immutable format repo:<owner>@<id>/<repo>@<id>."
  }
}

variable "github_environment" {
  description = "GitHub Environment whose OIDC tokens are trusted (NV-09-R08)."
  type        = string
  default     = "production"

  validation {
    condition     = var.github_environment == "production"
    error_message = "Only the protected production Environment may deploy (NV-09)."
  }
}

variable "content_safety_name" {
  description = "NV-21 1.2.0: Azure AI Content Safety account (also its custom subdomain)."
  type        = string
  default     = "cs-thehouse-u2"
}

variable "content_safety_sku" {
  description = "NV-21 1.2.0: F0 is the free tier; it stops at its quota instead of billing."
  type        = string
  default     = "F0"

  validation {
    condition     = var.content_safety_sku == "F0"
    error_message = "COST-001: only the free F0 tier is allowed."
  }
}

variable "app_identity_name" {
  description = "NV-21 1.2.0: user-assigned identity of the Container App (Content Safety only)."
  type        = string
  default     = "id-thehouse-u2-app"
}

variable "content_safety_enabled" {
  description = "NV-03 T20: false only in the disposable lifecycle environment (one F0 per subscription)."
  type        = bool
  default     = true
}

variable "existing_environment_id" {
  description = "NV-03 T20: id of an existing Container Apps environment to reuse (disposable lifecycle env only); null creates its own."
  type        = string
  default     = null

  validation {
    condition     = var.existing_environment_id == null || can(regex("^/subscriptions/[^/]+/resourceGroups/[^/]+/providers/Microsoft.App/managedEnvironments/[^/]+$", var.existing_environment_id))
    error_message = "existing_environment_id must be a Microsoft.App/managedEnvironments resource id."
  }
}

variable "cd_identity_enabled" {
  description = "NV-03 T20: false in the disposable lifecycle env so it never grants roles on shared resources."
  type        = bool
  default     = true
}

variable "application_insights_name" {
  description = "NV-03 1.3.0-u2: workspace-based Application Insights for the API telemetry."
  type        = string
  default     = "appi-thehouse-u2"
}

variable "application_insights_daily_cap_gb" {
  description = "NV-03 1.3.0-u2: own daily cap, at most half of the workspace cap so console logs keep room."
  type        = number
  default     = 0.05

  validation {
    condition     = var.application_insights_daily_cap_gb > 0 && var.application_insights_daily_cap_gb <= 0.05
    error_message = "COST-001: application_insights_daily_cap_gb must be greater than 0 and at most 0.05."
  }
}

variable "key_vault_enabled" {
  description = "NV-27 R03: Azure Key Vault Standard for the app secrets (estimated < $0.01 USD/month, M-BE-096 D4)."
  type        = bool
  default     = true
}

variable "key_vault_name" {
  description = "NV-27: globally unique Key Vault name (3-24 characters)."
  type        = string
  default     = "kv-thehouse-u2"

  validation {
    condition     = can(regex("^[a-zA-Z][a-zA-Z0-9-]{1,22}[a-zA-Z0-9]$", var.key_vault_name))
    error_message = "key_vault_name must be 3-24 letters, digits or hyphens, start with a letter."
  }
}

variable "security_monitor_enabled" {
  description = "NV-27 R06: read-only identity for the daily security monitoring workflow."
  type        = bool
  default     = true
}
