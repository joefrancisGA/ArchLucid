variable "tags" {
  type        = map(string)
  default     = {}
  description = "Caller tags merged after Application and optional FinOps keys."
}

variable "finops_environment" {
  type        = string
  default     = ""
  description = "Optional Environment tag for cost allocation."
}

variable "finops_cost_center" {
  type        = string
  default     = ""
  description = "Optional CostCenter tag for chargeback."
}