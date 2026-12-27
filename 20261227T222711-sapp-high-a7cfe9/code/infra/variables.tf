variable "name" {
  type        = string
  description = "Short application name, part of every resource name."

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{0,14}[a-z0-9]$", var.name))
    error_message = "The name must be 2 to 16 lower-case letters, digits or hyphens, so that every resource name stays within Azure's limits."
  }
}

variable "environment" {
  type        = string
  description = "dev or prod."

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment must be dev or prod."
  }
}

variable "location" {
  type        = string
  description = "Azure region."
  default     = "westeurope"
}

variable "api_image" {
  type        = string
  description = "Full image reference of the API, in the registry of registry_id."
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
