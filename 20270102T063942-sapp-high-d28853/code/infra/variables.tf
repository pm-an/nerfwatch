variable "name" {
  type        = string
  description = "Short application name, part of every resource name."
}

variable "environment" {
  type        = string
  description = "The environment: dev or prod."

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "The environment must be dev or prod."
  }
}

variable "location" {
  type        = string
  description = "Azure region of the resources."
  default     = "westeurope"
}

variable "api_image" {
  type        = string
  description = "Full reference of the API image in the registry given by registry_id."
}

variable "registry_id" {
  type        = string
  description = "Id of the existing container registry."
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
