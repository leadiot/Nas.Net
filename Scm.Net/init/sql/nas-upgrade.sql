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
 * Ver:7
 * Date: 2026-09-07
 */
/** 服务端保持本地路径，用于后续的一键恢复 */
ALTER TABLE [nas_cfg_folder] ADD COLUMN [local_path] varchar(1024);
ALTER TABLE [nas_cfg_folder] RENAME COLUMN [node] TO [remote_node];
ALTER TABLE [nas_cfg_folder] ADD COLUMN [remote_path] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [sync] tinyint;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [inc] tinyint;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [css] tinyint;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [feq_type] tinyint;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [feq_qty] int;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [feq_unit] tinyint;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [days] int;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [include_all] tinyint;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [include_cats] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [include_exts] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [include_docs] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [include_dirs] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [exclude_cats] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [exclude_exts] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [exclude_docs] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [exclude_dirs] varchar(1024);
ALTER TABLE [nas_cfg_folder] ADD COLUMN [min_size] int;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [min_unit] tinyint;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [max_size] int;
ALTER TABLE [nas_cfg_folder] ADD COLUMN [max_unit] tinyint;

/*
 * Ver:8
 * Date: 2026-09-13
 */
/** Otp相关 */
CREATE TABLE [nas_app_otp] (
  [id] INTEGER NOT NULL PRIMARY KEY,
  [issuer] varchar(128) NULL,
  [account] varchar(128) NOT NULL,
  [secret] varchar(128) NOT NULL,
  [secret_alg] INTEGER NOT NULL,
  [digits] INTEGER NOT NULL,
  [period] INTEGER NOT NULL,
  [terminal_id] INTEGER NOT NULL,
  [modify_time] INTEGER NOT NULL,
  [row_delete] INTEGER NOT NULL,
  [row_status] INTEGER NOT NULL,
  [create_time] INTEGER NOT NULL,
  [create_user] INTEGER NOT NULL,
  [update_time] INTEGER NOT NULL,
  [update_user] INTEGER NOT NULL,
  [user_id] INTEGER NOT NULL
);
CREATE TABLE [nas_app_otp_terminal] (
  [id] INTEGER NOT NULL PRIMARY KEY,
  [sys_id] INTEGER NOT NULL,
  [terminal_id] INTEGER NOT NULL,
  [modify_time] INTEGER NOT NULL,
  [row_delete] INTEGER NOT NULL,
  [row_status] INTEGER NOT NULL,
  [create_time] INTEGER NOT NULL,
  [create_user] INTEGER NOT NULL,
  [update_time] INTEGER NOT NULL,
  [update_user] INTEGER NOT NULL,
  [user_id] INTEGER NOT NULL
);

/*
 * Ver:9
 * Date: 2026-09-13
 */
ALTER TABLE [nas_app_otp] ADD COLUMN [sync_time] bigint NOT NULL DEFAULT 0;
UPDATE [nas_app_otp] SET [sync_time] = [modify_time];
ALTER TABLE [nas_app_otp_terminal] RENAME COLUMN [modify_time] TO [sync_time];

/*
 * Ver:10
 * Date: 2026-10-25
 */
/** 私密空间口令 */
CREATE TABLE [nas_res_secret] (
  [id] INTEGER NOT NULL PRIMARY KEY,
  [user_id] INTEGER NOT NULL,
  [pass_hash] varchar(256) NOT NULL,
  [pass_salt] varchar(64) NOT NULL,
  [pass_iter] INTEGER NOT NULL,
  [row_delete] INTEGER NOT NULL DEFAULT 0,
  [row_status] INTEGER NOT NULL,
  [create_time] INTEGER NOT NULL,
  [create_user] INTEGER NOT NULL,
  [update_time] INTEGER NOT NULL,
  [update_user] INTEGER NOT NULL
);
CREATE INDEX [IDX_nas_res_secret_user_id] ON [nas_res_secret] ([user_id]);

/*
 * Ver:11
 * Date: 2026-10-27
 */
/** 图像添加索引 */
CREATE INDEX "IDX_NAS_DOC_IMAGE_RES_ID" ON "nas_doc_image" ("res_id");
CREATE INDEX "IDX_NAS_DOC_IMAGE_COLOR_IMAGE_ID" ON "nas_doc_image_color" ("image_id");
CREATE INDEX "IDX_NAS_DOC_IMAGE_DATE_DATE" ON "nas_doc_image_date" ("date");
CREATE INDEX "IDX_NAS_DOC_IMAGE_FACE_IMAGE_ID" ON "nas_doc_image_face" ("image_id");
CREATE INDEX "IDX_NAS_DOC_IMAGE_FACE_FACE_GROUP_ID" ON "nas_doc_image_face" ("face_group_id");
CREATE INDEX "IDX_NAS_DOC_IMAGE_TAG_IMAGE_ID" ON "nas_doc_image_tag" ("image_id");
CREATE INDEX "IDX_NAS_LOG_FILE_FOLDER_ID" ON "nas_log_file" ("folder_id");