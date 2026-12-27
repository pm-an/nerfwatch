variable "name" {
  description = "Short application name, part of every resource name."
  type        = string

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{0,14}[a-z0-9]$", var.name))
    error_message = "The name must have 2 to 16 lower-case letters, digits or hyphens, and start with a letter."
  }
}

variable "environment" {
  description = "The environment to create: dev or prod."
  type        = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment must be dev or prod."
  }
}

variable "location" {
  description = "Azure region of every resource."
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

  validation {
    condition     = !can(regex("[;'\"]", var.database_password))
    error_message = "The password must not contain a semicolon or a quote, because they end a value in a connection string."
  }
}

variable "alert_email" {
  description = "Address that receives alerts."
  type        = string
}

variable "tenant_id" {
  description = "Entra tenant of the key vault."
  type        = string
}
