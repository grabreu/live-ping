# 0002. AWS resources created by hand

- **Status:** accepted
- **Date:** 2026-12-29

## Context

This is the first project on AWS, and learning the services is part of its goal. The other projects manage their infrastructure with Terraform.

## Decision

Create and configure the AWS resources by hand for now, and record each step in the [setup runbook](../runbooks/setup.md).

This replaces the part of [0001](0001-aws-lambda-zip-deploy.md) that says Terraform owns the function configuration. The rest of 0001 still applies.

## Consequences

Each resource and permission is seen and configured directly.

Nothing detects a difference between the runbook and the AWS account, and recreating the infrastructure means running the runbook step by step.

The pipeline still only replaces the code of the functions.

Moving to Terraform later means importing the resources or recreating them, and a new ADR.
