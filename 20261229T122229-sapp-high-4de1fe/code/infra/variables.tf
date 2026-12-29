variable "name" {
  type        = string
  description = "Short application name, part of every resource name."
}

variable "environment" {
  type        = string
  description = "dev or prod."

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment must be dev or prod."
  }
}

variable "location" {
  type        = string
  description = "Azure region of every resource."
  default     = "westeurope"
}

variable "api_image" {
  type        = string
  description = "Full image reference of the API, in the registry of registry_id."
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
