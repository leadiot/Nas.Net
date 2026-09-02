/*
 * Ver:1
 * Date: 2026-02-06
 */

/*
 * Ver:2
 * Date: 2026-07-23
 */
INSERT INTO [scm_sys_menu]([id],[client],[types],[lang],[codec],[namec],[icon],[pid],[uri],[layer],[od],[visible],[enabled],[fullpage],[keep_alive],[active],[redirect],[view],[color],[layout],[width],[height],[resizable],[center],[show_in_desktop],[show_in_taskbar],[row_delete],[row_status],[create_time],[create_user],[update_time],[update_user]) VALUES (2062402823894732800,10,1,'zh-cn','app-nas','云空间','ms-cloud',2055888578361298944,'/nas',1,2,1,1,0,1,NULL,NULL,'Nas',NULL,2,0,0,1,0,1,0,1,1,1780550125465,1000000000000001030,1780550164083,1000000000000001030);
INSERT INTO [scm_ur_role_auth]([role_id],[od],[auth_id],[api],[types],[row_status],[create_time],[create_user],[update_time],[update_user]) VALUES (1000000000000001030,0,2062402823894732800,null,1,1,1779098813962,1000000000000001030,1779098813962,1000000000000001030);

UPDATE [scm_sys_menu] SET [row_status] = 2 WHERE [id] = 2055889266013245440;

CREATE INDEX [IDX_nas_res_file_path] ON [nas_res_file] ([path]);
CREATE INDEX [IDX_nas_res_file_dir_id_name] ON [nas_res_file] ([dir_id], [name]);

/*
 * Ver:3
 * Date: XXX
 */

/*
 * Ver:4
 * Date: XXX
 */

/*
 * Ver:5
 * Date: 2026-08-25
 */
ALTER TABLE [nas_res_file] ADD COLUMN [label] varchar(256);
UPDATE [nas_res_file] SET [label] = [name];

INSERT INTO [scm_sys_menu] ([id],[client],[types],[lang],[codec],[namec],[icon],[pid],[uri],[layer],[od],[visible],[enabled],[fullpage],[keep_alive],[active],[redirect],[view],[color],[layout],[width],[height],[resizable],[center],[show_in_desktop],[show_in_taskbar],[row_delete],[row_status],[create_time],[create_user],[update_time],[update_user]) VALUES (2055888838861586432,10,1,'zh-cn','app-computer','云电脑','ms-computer',2055888578361298944,'/computer',1,55,1,1,0,1,NULL,NULL,'Computer',NULL,2,800,600,1,0,1,0,1,1,1785909540273,1000000000000001030,1785909588817,1000000000000001030);
INSERT INTO [scm_ur_role_auth] ([role_id],[od],[auth_id],[api],[types],[row_status],[create_time],[create_user],[update_time],[update_user]) VALUES (1000000000000001030,0,2055888838861586432,null,1,1,1785909601082,1000000000000001030,1785909601082,1000000000000001030);

UPDATE [nas_res_file] SET [label] = [name] WHERE [label] IS NULL;

/*
 * Ver:6
 * Date: TODO
 */
ALTER TABLE [scm_gtd_header] ADD COLUMN [modify_time] bigint NOT NULL DEFAULT 0;
ALTER TABLE [scm_gtd_header] ADD COLUMN [terminal_id] bigint NOT NULL DEFAULT 0;