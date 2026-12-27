variable "name" {
  description = "Short application name, part of every resource name."
  type        = string

  validation {
    condition     = can(regex("^[a-z](-?[a-z0-9])+$", var.name)) && length(var.name) <= 16
    error_message = "The name has 2 to 16 lowercase letters, digits and single hyphens and starts with a letter: the key vault allows no more."
  }
}

variable "environment" {
  description = "Environment to deploy: dev or prod."
  type        = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment is dev or prod."
  }
}

variable "location" {
  description = "Azure region of all resources. It has to offer static web apps."
  type        = string
  default     = "westeurope"
}

variable "api_image" {
  description = "Full reference of the API image in the container registry."
  type        = string
}

variable "registry_id" {
  description = "Resource ID of the existing container registry."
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
  description = "Microsoft Entra tenant of the key vault."
  type        = string
}
