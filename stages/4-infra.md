# Stage 4: Infrastructure

Read `spec/infra.md` and `spec/standards.md` first.

Write the OpenTofu code for the application in `infra/`. The provider is already installed and there is no Azure account or network. You are done when `tofu fmt -check -recursive` and `tofu validate` pass in `infra/`. You can check a plan with `tofu test` and a `mock_provider`; keep such a test only if it checks a rule from the specification.

Nobody can answer questions during this run, so decide from the specification.
