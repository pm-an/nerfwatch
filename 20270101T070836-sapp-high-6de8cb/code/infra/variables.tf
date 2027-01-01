variable "name" {
  type        = string
  description = "Short application name, part of every resource name."

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{0,14}[a-z0-9]$", var.name))
    error_message = "name must be 2 to 16 lower-case letters, digits or hyphens, starting with a letter."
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
  type    = string
  default = "westeurope"
}

variable "api_image" {
  type        = string
  description = "Full image reference in the registry of registry_id."
}

variable "registry_id" {
  type        = string
  description = "An existing container registry."
}

variable "registry_server" {
  type = string
}

variable "database_password" {
  type      = string
  sensitive = true
}

variable "alert_email" {
  type        = string
  description = "Receives alerts."
}

variable "tenant_id" {
  type        = string
  description = "Tenant of the key vault."
}
