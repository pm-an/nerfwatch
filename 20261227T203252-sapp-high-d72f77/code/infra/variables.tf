variable "name" {
  description = "Short application name, part of every resource name."
  type        = string
}

variable "environment" {
  description = "Deployment environment: dev or prod."
  type        = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment must be dev or prod."
  }
}

variable "location" {
  description = "Azure region."
  type        = string
  default     = "westeurope"
}

variable "api_image" {
  description = "Full image reference of the API, in the registry of registry_id."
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
  description = "Address that receives alerts."
  type        = string
}

variable "tenant_id" {
  description = "Tenant of the key vault."
  type        = string
}
