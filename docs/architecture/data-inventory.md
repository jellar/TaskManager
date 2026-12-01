# Personal data inventory (GDPR record of processing input)

Update in the same PR that adds or changes personal data (Definition of Done).

| Data | Entity.Field | Purpose | Lawful basis | Retention | Erasure handling (PRD-12) |
| --- | --- | --- | --- | --- | --- |
| Name, email | User.DisplayName, User.Email | Account, mentions, notifications | Contract | Account lifetime + 30 days | Delete user; anonymise authored content to "Deleted user" |
| Entra object ID | User.EntraObjectId | Authentication | Contract | Account lifetime | Delete |
| Free text that may contain personal data | Issue.Description, Comment.Body | Core service | Contract (controller: tenant) | Tenant lifetime | Tenant deletion; user-requested edits via tenant admin |
| Attachments | Attachment.BlobUri | Core service | Contract | Tenant lifetime | Blob deleted with tenant/issue |
| AI prompt text | AiInteraction.PromptRef (blob) | Debugging AI quality | Legitimate interest | 30 days | Lifecycle policy auto-delete |
| IP address, user agent | Logs (App Insights) | Security, diagnostics | Legitimate interest | 30 days | Retention policy |
