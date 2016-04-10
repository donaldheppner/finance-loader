alter table [TransactionTags] drop constraint [FK_dbo.TransactionTags_dbo.Transaction_Transaction_TransactionId];
alter table [TransactionTags] drop constraint [FK_dbo.TransactionTags_dbo.Tag_Tag_TagId]

drop table [TransactionTags];

alter table [Transaction] drop constraint [FK_dbo.Transaction_dbo.Category_Category_CategoryId];
alter table [Transaction] drop constraint [FK_dbo.Transaction_dbo.Category_CategoryOverride_CategoryId];
alter table [Transaction] drop constraint [FK_dbo.Transaction_dbo.Source_Source_SourceId];

drop table [Transaction];

drop table [Category];
drop table [Source];
drop table [Tag];
