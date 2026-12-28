variable "name" {
  description = "Short application name, part of every resource name."
  type        = string
  nullable    = false

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{0,14}[a-z0-9]$", var.name))
    error_message = "The name has 2 to 16 lowercase letters, digits and hyphens, starts with a letter and does not end with a hyphen."
  }
}

variable "environment" {
  description = "The environment to deploy: dev or prod."
  type        = string
  nullable    = false

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment is dev or prod."
  }
}

variable "location" {
  description = "Azure region of all resources."
  type        = string
  default     = "westeurope"
  nullable    = false
}

variable "api_image" {
  description = "Full reference of the API image in the container registry."
  type        = string
  nullable    = false
}

variable "registry_id" {
  description = "Resource id of the existing container registry."
  type        = string
  nullable    = false
}

variable "registry_server" {
  description = "Login server of the existing container registry."
  type        = string
  nullable    = false
}

variable "database_password" {
  description = "Password of the database administrator."
  type        = string
  sensitive   = true
  nullable    = false
}

variable "alert_email" {
  description = "Address that receives alerts."
  type        = string
  nullable    = false
}

variable "tenant_id" {
  description = "Microsoft Entra tenant of the key vault."
  type        = string
  nullable    = false
}
