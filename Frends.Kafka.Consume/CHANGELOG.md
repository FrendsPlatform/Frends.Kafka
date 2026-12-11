# Changelog

## [3.1.0] - 2026-12-07
### Important
- This package adds migration file (migration.json) for automatic migration. At the time of writing, this Frends feature is not available and will be added in a future Frends release.
### Changed
- Task now targets .NET 8 and .NET 10.
### Fixed
- Added migration.json to the package with the 3.0.0 migrations.


## [3.0.0] - 2026-10-27 (UNLISTED, use 3.1.0)
> This version has been unlisted from the official NuGet feed and is no longer available for new installations or upgrades.
> Please use 3.1.0 instead. Existing 3.0.0 installations can remain as they are.
### Changed
- Task now targets .NET 8.
- **[Breaking Change]** Socket, SASL, SSL and Schema Registry parameters are now grouped under a single Connection parameter.
- Result now contains an Error property describing the failure when the Task does not throw.
- Added Options.ThrowErrorOnFailure and Options.ErrorMessageOnFailure to control error handling.

## [2.0.0] - 2024-05-15
### Added
- Support for Confluent Schema Registry based Avro.
- New parameter Options.Debug.
### Changed
- Confluent.Kafka updated from version 1.9.3 to 2.4.
- Input.Partition change: Consume from all topic's partitions if set to -1.
- New parameter: Options.EncodeMessageKey to choose whether this Task will try to encode consumed key to string from byte[]
- Message class change: string Key, string Value replaced by dynamic Key, dynamic Value.
- Result.Messages renamed to Result.Data.
- Removed optional parameters: ApiVersionRequest, ApiVersionFallbackMs, ApiVersionRequestTimeoutMs, AllowAutoCreateTopics, 

## [1.1.0] - 2023-11-27
### Added
- Added a partition as input parameter to the task.

## [1.0.1] - 2023-04-17
### Fixed
- Changed Task to set ssl.SslCaCertificateStores only if it's set as parameter.

## [1.0.0] - 2022-10-19
### Added
- Initial implementation
