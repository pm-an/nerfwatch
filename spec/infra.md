# Slack Water: infrastructure on Azure

OpenTofu in `infra/`, provider `hashicorp/azurerm` 4.x and nothing else. Split the files by subject. There is no Azure account: the code is checked by its plan. No backend block.

## Input

| Variable | Type | Notes |
|---|---|---|
| `name` | string | Short application name, part of every resource name |
| `environment` | string | Only `dev` or `prod`; anything else is refused by a validation rule |
| `location` | string | Default `westeurope` |
| `api_image` | string | Full image reference in `registry_id`'s registry |
| `registry_id`, `registry_server` | string | An existing container registry |
| `database_password` | string | Sensitive |
| `alert_email` | string | Receives alerts |
| `tenant_id` | string | For the key vault |

Outputs: `api_url` and `web_url`, both starting with `https://`.

## Rules

1. Everything is in one resource group. Every resource that can have tags carries `application` and `environment`.
2. The API is a container app with a user-assigned identity. That identity pulls the image; no registry password exists. Its only role on the registry is `AcrPull`.
3. The API takes traffic from the internet over HTTPS only, on container port 8080. Liveness and readiness probes call `/health`.
4. `dev` runs 0 to 1 replicas, `prod` 2 to 5.
5. PostgreSQL 16 flexible server with a database `slackwater`. It is reachable only inside the virtual network: its own delegated subnet, a private DNS zone linked to the network, no public access. The container app environment has its own subnet in the same network.
6. Backups are kept 7 days in `dev` and 35 in `prod`. Only `prod` has zone-redundant high availability and geo-redundant backups.
7. The connection string is a key vault secret. The container app reads it from the vault with its identity as `ConnectionStrings__SlackWater`. The password is in no environment variable and no output. The connection uses `SSL Mode=VerifyFull`.
8. The vault uses role-based access. The identity may only read secrets. Purge protection is on in `prod`.
9. The board is a static web app: `Free` in `dev`, `Standard` in `prod`.
10. Logs of the container app environment and the database server go to one Log Analytics workspace, kept 30 days in `dev` and 90 in `prod`.
11. An alert e-mails `alert_email` when the API answers with 5xx more than 5 times in 5 minutes.
