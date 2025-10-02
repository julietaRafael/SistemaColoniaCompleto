using Colonia.LoginApi.Models;
using Dapper;
using Microsoft.AspNetCore.Http;
using MySqlConnector;

namespace Colonia.LoginApi.Endpoints
{
    public static class MonitorEndpoints
    {
        public static IEndpointRouteBuilder MapMonitorEndpoints(this IEndpointRouteBuilder app)
        {
            // Dashboard del monitor
            app.MapGet("/api/monitor/dashboard", async (HttpContext context, MySqlConnection conn) =>
            {
                var userId = context.User.FindFirst("id")?.Value;
                if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                // 1. Obtener grupo del monitor
                var groupSql = @"SELECT g.group_id, g.name 
                                FROM monitor_group mg 
                                JOIN `groups` g ON mg.group_id = g.group_id 
                                WHERE mg.monitor_user_id = @userId 
                                AND (mg.end_date IS NULL OR mg.end_date >= CURDATE()) 
                                LIMIT 1";

                var group = await conn.QueryFirstOrDefaultAsync(groupSql, new { userId = int.Parse(userId) });
                if (group == null) return Results.NotFound(new { message = "No tiene grupo asignado" });

                // 2. Obtener niños del grupo
                var childrenSql = @"SELECT c.child_id, c.first_name, c.last_name, 
                                   c.allergies, c.medications, c.emergency_contact_name,
                                   c.emergency_contact_phone, c.medical_notes
                                   FROM children c
                                   JOIN child_group_enrollments cge ON c.child_id = cge.child_id
                                   WHERE cge.group_id = @groupId 
                                   AND (cge.end_date IS NULL OR cge.end_date >= CURDATE())";

                var children = await conn.QueryAsync(childrenSql, new { groupId = group.group_id });

                // 3. Obtener actividades de hoy
                var activitiesSql = @"SELECT a.name, asch.start_datetime, asch.end_datetime, asch.location
                                     FROM activity_schedule asch
                                     JOIN activities a ON asch.activity_id = a.activity_id
                                     WHERE asch.group_id = @groupId 
                                     AND DATE(asch.start_datetime) = CURDATE()
                                     ORDER BY asch.start_datetime";

                var activities = await conn.QueryAsync(activitiesSql, new { groupId = group.group_id });

                return Results.Ok(new
                {
                    group = new { id = group.group_id, name = group.name },
                    children = children,
                    activities = activities,
                    totalChildren = children.Count(),
                    activitiesToday = activities.Count()
                });
            }).RequireAuthorization();

            // Registrar asistencia
            app.MapPost("/api/monitor/attendance", async (HttpContext context, MySqlConnection conn, AttendanceRequest request) =>
            {
                var userId = context.User.FindFirst("id")?.Value;
                if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                // Buscar schedule_id para la actividad de hoy
                var scheduleSql = @"SELECT schedule_id FROM activity_schedule 
                                   WHERE group_id = (SELECT group_id FROM monitor_group WHERE monitor_user_id = @userId)
                                   AND DATE(start_datetime) = CURDATE() 
                                   LIMIT 1";

                var scheduleId = await conn.QueryFirstOrDefaultAsync<int?>(scheduleSql, new { userId = int.Parse(userId) });

                if (!scheduleId.HasValue)
                    return Results.BadRequest(new { message = "No hay actividades programadas para hoy" });

                // Insertar o actualizar asistencia
                var sql = @"INSERT INTO attendance (child_id, schedule_id, status, recorded_at, comments)
                           VALUES (@ChildId, @ScheduleId, @Status, NOW(), @Comments)
                           ON DUPLICATE KEY UPDATE status = @Status, recorded_at = NOW(), comments = @Comments";

                await conn.ExecuteAsync(sql, new
                {
                    request.ChildId,
                    ScheduleId = scheduleId.Value,
                    request.Status,
                    request.Comments
                });

                return Results.Ok(new { message = "Asistencia registrada correctamente" });
            }).RequireAuthorization();

            return app;
        }

        // RECORD CORREGIDO - AGREGAR COMMENTS
        public record AttendanceRequest(int ChildId, string Status, string Comments);
    }
}