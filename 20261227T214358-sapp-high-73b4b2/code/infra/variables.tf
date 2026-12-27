variable "name" {
  description = "Short application name, part of every resource name."
  type        = string

  validation {
    condition     = can(regex("^[a-z]([a-z0-9]|-[a-z0-9]){0,15}$", var.name)) && length(var.name) <= 16
    error_message = "The name takes at most 16 lower-case letters, digits and single hyphens, and starts with a letter."
  }
}

variable "environment" {
  description = "dev or prod."
  type        = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment is either dev or prod."
  }
}

variable "location" {
  description = "Azure region."
  type        = string
  default     = "westeurope"
}

variable "api_image" {
  description = "Full image reference of the API in the registry."
  type        = string
}

variable "registry_id" {
  description = "Resource id of an existing container registry."
  type        = string
}

variable "registry_server" {
  description = "Login server of that registry."
  type        = string
}

variable "database_password" {
  description = "Password of the database administrator."
  type        = string
  sensitive   = true
}

variable "alert_email" {
  description = "Receives alerts."
  type        = string
}

variable "tenant_id" {
  description = "Tenant of the key vault."
  type        = string
}
