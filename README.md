# VyshBuild

## 1. Project Overview

VyshBuild is a microservices-based system for submitting and analyzing student programming assignments. Students submit project archives through a single API Gateway. The system stores the submitted files, performs basic structural checks, and generates build analysis reports.

The application uses synchronous HTTP communication between three independent services.

## 2. Architecture

### File Storage Service
- Accepts uploaded student project archives.
- Stores files and their metadata.
- Provides endpoints to retrieve stored files and metadata.
- Does not perform build analysis.

### File Analysis Service
- Receives project archives and submission information.
- Performs heuristic structural checks.
- Generates Passed or Failed analysis reports.
- Saves reports as JSON files.
- Provides endpoints to retrieve individual reports and reports by assignment.

### API Gateway
- Provides a single entry point for student submissions.
- Validates incoming submission data.
- Coordinates communication between File Storage and File Analysis.
- Returns the analysis result to the student.
- Handles downstream service errors.

## 3. Submission Workflow

1. A student sends a project archive, student name, and assignment ID to the API Gateway.
2. The Gateway generates a submission ID.
3. The Gateway sends the archive to File Storage.
4. File Storage saves the archive and returns its artifact ID.
5. The Gateway retrieves the stored archive.
6. The Gateway sends the archive and submission information to File Analysis.
7. File Analysis checks the archive structure and determines the result.
8. File Analysis saves the report.
9. The Gateway returns the report to the student.

Communication between services is synchronous using HTTP requests.

## 4. API Endpoints

### API Gateway — port 5161

| Method | Endpoint | Description |
|---|---|---|
| POST | /api/submissions | Submit a student project |

Required multipart form fields:
- studentName
- assignmentId
- file

### File Storage Service — port 5059

| Method | Endpoint | Description |
|---|---|---|
| POST | /api/artifacts | Upload an artifact |
| GET | /api/artifacts/{id} | Download an artifact |
| GET | /api/artifacts/{id}/metadata | Retrieve artifact metadata |

### File Analysis Service — port 5269

| Method | Endpoint | Description |
|---|---|---|
| POST | /api/analysis | Analyze a project archive |
| GET | /api/reports/{id} | Retrieve an individual report |
| GET | /api/reports/assignment/{assignmentId} | Retrieve reports for an assignment |

Swagger documentation is available for each service.

## 5. Analysis Heuristic

The system uses heuristic structural analysis instead of performing actual compilation.

The analysis checks:
- Whether the uploaded archive is readable and valid.
- Whether the archive contains files.
- Whether the archive contains recognizable project structure.

Supported project indicators include:
- .NET: .csproj or .sln files.
- C++: .cpp files and CMakeLists.txt.
- Python: .py files.

The report contains the submission ID, artifact ID, assignment ID, student name, status, success flag, analysis details, and analysis timestamp.

A Passed result means the basic structural checks succeeded. It does not guarantee that the project compiles or runs correctly.

## 6. Error Handling

The Gateway handles downstream communication failures.

- HTTP 503 is returned when a downstream service is unavailable or times out.
- HTTP 502 is returned
