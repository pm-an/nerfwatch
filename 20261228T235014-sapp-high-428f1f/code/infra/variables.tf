variable "name" {
  type        = string
  description = "Short application name, part of every resource name."

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{1,14}[a-z0-9]$", var.name))
    error_message = "The name has 3 to 16 lower-case letters, digits or hyphens, so that it fits in the name of a key vault."
  }
}

variable "environment" {
  type        = string
  description = "The environment: dev or prod."

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment is dev or prod."
  }
}

variable "location" {
  type        = string
  description = "The Azure region of all resources."
  default     = "westeurope"
}

variable "api_image" {
  type        = string
  description = "Full reference of the API image in the container registry."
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
  description = "Address that receives alerts."
}

variable "tenant_id" {
  type        = string
  description = "Tenant of the key vault."
}
