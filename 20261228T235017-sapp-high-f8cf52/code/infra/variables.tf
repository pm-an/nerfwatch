variable "name" {
  type        = string
  description = "Short application name, part of every resource name."

  validation {
    # The key vault name, the tightest of them, must stay within 24 characters.
    condition     = can(regex("^[a-z](-?[a-z0-9])+$", var.name)) && length(var.name) <= 16
    error_message = "name must be 2 to 16 lowercase letters, digits and single hyphens, starting with a letter."
  }
}

variable "environment" {
  type        = string
  description = "dev or prod."

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "environment must be dev or prod."
  }
}

variable "location" {
  type        = string
  description = "Azure region."
  default     = "westeurope"
}

variable "api_image" {
  type        = string
  description = "Full image reference of the API in the registry of registry_id."
}

variable "registry_id" {
  type        = string
  description = "Resource id of the existing container registry."
}

variable "registry_server" {
  type        = string
  description = "Login server of the existing container registry."
}

variable "database_password" {
  type        = string
  description = "Password of the database administrator."
  sensitive   = true
}

variable "alert_email" {
  type        = string
  description = "Receives the alerts."
}

variable "tenant_id" {
  type        = string
  description = "Tenant of the key vault."
}
