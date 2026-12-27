variable "name" {
  description = "Short application name, part of every resource name."
  type        = string

  validation {
    condition     = length(var.name) <= 16 && can(regex("^[a-z][a-z0-9]*(-[a-z0-9]+)*$", var.name))
    error_message = "Use at most 16 lower-case letters, digits and single hyphens, starting with a letter. The key vault allows no more."
  }
}

variable "environment" {
  description = "The environment to run: dev or prod."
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
  description = "Full reference of the API image in the container registry."
  type        = string
}

variable "registry_id" {
  description = "Resource id of the existing container registry."
  type        = string
}

variable "registry_server" {
  description = "Host name of the existing container registry."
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
  description = "Entra tenant of the key vault."
  type        = string
}
