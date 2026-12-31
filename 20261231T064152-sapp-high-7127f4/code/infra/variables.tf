variable "name" {
  description = "Short application name, part of every resource name."
  type        = string

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{1,14}[a-z0-9]$", var.name))
    error_message = "The name needs 3 to 16 lowercase letters, digits or hyphens, because a key vault name has at most 24 characters."
  }
}

variable "environment" {
  description = "The stage this deployment serves: dev or prod."
  type        = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment must be dev or prod."
  }
}

variable "location" {
  description = "Azure region of all resources."
  type        = string
  default     = "westeurope"
}

variable "api_image" {
  description = "Full reference of the API image in the registry."
  type        = string
}

variable "registry_id" {
  description = "Resource id of the existing container registry."
  type        = string
}

variable "registry_server" {
  description = "Login server of the existing container registry."
  type        = string
}

variable "database_password" {
  description = "Password of the database administrator."
  type        = string
  sensitive   = true
}

variable "alert_email" {
  description = "Address that receives alerts."
  type        = string
}

variable "tenant_id" {
  description = "Microsoft Entra tenant of the key vault."
  type        = string
}
