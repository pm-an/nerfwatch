variable "name" {
  description = "Short application name, part of every resource name."
  type        = string

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{0,14}[a-z0-9]$", var.name)) && !strcontains(var.name, "--")
    error_message = "Use 2 to 16 lowercase letters, digits and single hyphens, starting with a letter: the key vault allows no more."
  }
}

variable "environment" {
  description = "The stage of the application: dev or prod."
  type        = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment is dev or prod."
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
    error_message = "The password may not contain a semicolon or a quote: they end a value in a connection string."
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
