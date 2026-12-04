# API routes

| Method | Path | Request | Response |
|---|---|---|---|
| POST | /api/auth/login | LoginRequest | LoginResponse |
| POST | /api/auth/refresh | RefreshRequest | LoginResponse |
| POST | /api/auth/logout | RefreshRequest |  |
| GET | /api/auth/me |  | UserDto |
| POST | /api/auth/change-password | ChangePasswordRequest | LoginResponse |
| GET | /api/student/certificates/{id}/download |  |  |
| GET | /api/student/certificates |  | List<CertificateDto> |
| POST | /api/student/certificates/{id}/claim |  | CertificateDto |
| GET | /api/teacher/certificates |  | TeacherCertificateDtoPagedResult |
| GET | /api/certificates/verify/{number} |  | VerifyCertificateDto |
| GET | /api/chat/conversations |  | List<ConversationDto> |
| POST | /api/chat/conversations/with/{studentId} |  | ConversationDto |
| GET | /api/chat/conversation |  | ConversationDto |
| GET | /api/chat/conversations/{id}/messages |  | List<ChatMessageDto> |
| POST | /api/chat/conversations/{id}/messages | SendMessageRequest | ChatMessageDto |
| POST | /api/chat/conversations/{id}/attachment | object | ChatMessageDto |
| POST | /api/chat/conversations/{id}/read |  |  |
| GET | /api/chat/unread-count |  |  |
| GET | /api/chat/attachments/{messageId} |  |  |
| GET | /api/courses |  | CourseListItemDtoPagedResult |
| POST | /api/courses | CreateCourseRequest | CourseDetailsDto |
| GET | /api/courses/{id} |  | CourseDetailsDto |
| PUT | /api/courses/{id} | UpdateCourseRequest | CourseDetailsDto |
| DELETE | /api/courses/{id} |  |  |
| PATCH | /api/courses/{id}/publish |  |  |
| PATCH | /api/courses/{id}/unpublish |  |  |
| POST | /api/courses/{id}/access-code/regenerate |  | AccessCodeDto |
| PATCH | /api/courses/{id}/settings | CourseSettingsRequest |  |
| GET | /api/courses/{id}/students |  | List<CourseStudentDto> |
| GET | /api/teacher/dashboard |  | TeacherDashboardDto |
| GET | /health |  |  |
| POST | /api/sections/{sectionId}/lessons | UpsertLessonRequest | LessonDto |
| PUT | /api/lessons/{id} | UpsertLessonRequest | LessonDto |
| DELETE | /api/lessons/{id} |  |  |
| PUT | /api/sections/{sectionId}/lessons/reorder | List<ReorderItem> |  |
| GET | /api/levels |  | List<LevelDto> |
| POST | /api/levels | UpsertLevelRequest | LevelDto |
| PUT | /api/levels/{id} | UpsertLevelRequest | LevelDto |
| DELETE | /api/levels/{id} |  |  |
| POST | /api/courses/{id}/thumbnail | object |  |
| POST | /api/lessons/{id}/file | object |  |
| GET | /api/lessons/{id}/file |  |  |
| GET | /api/student/lessons/{id}/file |  |  |
| POST | /api/student/notes | CreateNoteRequest | NoteRequestDto |
| GET | /api/student/notes |  | List<NoteRequestDto> |
| GET | /api/student/notes/files/{fileId} |  |  |
| GET | /api/teacher/notes |  | TeacherNoteDtoPagedResult |
| GET | /api/teacher/notes/{id} |  | TeacherNoteDetailsDto |
| POST | /api/teacher/notes/{id}/deliver | object | TeacherNoteDetailsDto |
| PATCH | /api/teacher/notes/{id}/reject | RejectNoteRequest | TeacherNoteDetailsDto |
| GET | /api/notifications |  | NotificationDtoPagedResult |
| GET | /api/notifications/unread-count |  |  |
| PATCH | /api/notifications/{id}/read |  |  |
| POST | /api/notifications/read-all |  |  |
| DELETE | /api/notifications/{id} |  |  |
| GET | /api/profile |  | ProfileDto |
| PUT | /api/profile | UpdateProfileRequest | ProfileDto |
| POST | /api/profile/avatar | object |  |
| GET | /api/public/reviews |  | PublicReviewDtoPagedResult |
| GET | /api/public/reviews/summary |  | PublicReviewSummaryDto |
| PUT | /api/questions/{id} | UpsertQuestionRequest | QuestionDto |
| DELETE | /api/questions/{id} |  |  |
| POST | /api/courses/{courseId}/quizzes | UpsertQuizRequest | QuizDto |
| GET | /api/quizzes/{id} |  | QuizDto |
| PUT | /api/quizzes/{id} | UpsertQuizRequest | QuizDto |
| DELETE | /api/quizzes/{id} |  |  |
| PATCH | /api/quizzes/{id}/publish |  |  |
| PATCH | /api/quizzes/{id}/unpublish |  |  |
| POST | /api/quizzes/{id}/questions | UpsertQuestionRequest | QuestionDto |
| PUT | /api/quizzes/{id}/questions/reorder | List<ReorderItem> |  |
| GET | /api/quizzes/{id}/attempts |  | QuizAttemptsReportDto |
| GET | /api/student/courses/{id}/review |  | MyReviewDto |
| POST | /api/student/courses/{id}/review | UpsertReviewRequest | ReviewDto |
| PUT | /api/student/courses/{id}/review | UpsertReviewRequest | ReviewDto |
| GET | /api/student/reviews/pending |  | List<PendingReviewDto> |
| GET | /api/teacher/reviews |  | TeacherReviewDtoPagedResult |
| GET | /api/teacher/reviews/summary |  | ReviewSummaryDto |
| PATCH | /api/teacher/reviews/{id}/seen |  |  |
| POST | /api/teacher/reviews/seen-all |  |  |
| POST | /api/courses/{courseId}/sections | UpsertSectionRequest | SectionDto |
| PUT | /api/sections/{id} | UpsertSectionRequest | SectionDto |
| DELETE | /api/sections/{id} |  |  |
| PUT | /api/courses/{courseId}/sections/reorder | List<ReorderItem> |  |
| GET | /api/student/explore |  | ExploreItemDtoPagedResult |
| GET | /api/student/courses/{id} |  | StudentCourseDetailsDto |
| POST | /api/student/courses/{id}/enroll | JoinCourseRequest | EnrollResultDto |
| POST | /api/student/courses/join | JoinCourseRequest | EnrollResultDto |
| GET | /api/student/my-courses |  | List<MyCourseDto> |
| GET | /api/student/courses/{id}/learn |  | LearnDto |
| POST | /api/student/lessons/{id}/complete |  | LessonCompleteResultDto |
| PUT | /api/student/lessons/{id}/position | UpdatePositionRequest |  |
| GET | /api/student/home |  | StudentHomeDto |
| GET | /api/student/quizzes/{id} |  | StudentQuizDto |
| POST | /api/student/quizzes/{id}/start |  | StartAttemptResponse |
| POST | /api/student/attempts/{attemptId}/submit | SubmitAttemptRequest | AttemptResultDto |
| GET | /api/student/attempts/{attemptId} |  | AttemptResultDto |
| GET | /api/students |  | StudentListItemDtoPagedResult |
| POST | /api/students | CreateStudentRequest | StudentListItemDto |
| GET | /api/students/{id} |  | StudentDetailsDto |
| PUT | /api/students/{id} | UpdateStudentRequest | StudentListItemDto |
| DELETE | /api/students/{id} |  |  |
| PATCH | /api/students/{id}/level | ChangeLevelRequest |  |
| PATCH | /api/students/{id}/status | SetStatusRequest |  |
| POST | /api/students/{id}/reset-password | ResetPasswordRequest |  |
