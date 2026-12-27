variable "name" {
  description = "Short application name, part of every resource name."
  type        = string

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{0,14}[a-z0-9]$", var.name))
    error_message = "The name has 2 to 16 lowercase letters, digits and hyphens, because the name of a key vault has room for no more."
  }
}

variable "environment" {
  description = "The environment to create: dev or prod."
  type        = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment is dev or prod."
  }
}

variable "location" {
  description = "The Azure region of every resource."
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
  description = "Address that receives the alerts."
  type        = string
}

variable "tenant_id" {
  description = "Tenant of the key vault."
  type        = string
}
