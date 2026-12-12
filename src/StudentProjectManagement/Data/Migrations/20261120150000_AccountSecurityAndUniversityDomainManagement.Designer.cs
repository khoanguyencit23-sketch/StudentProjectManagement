using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

public sealed partial class AccountSecurityAndUniversityDomainManagement
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
    
    #pragma warning disable 612, 618
                modelBuilder
                    .HasAnnotation("ProductVersion", "8.0.32")
                    .HasAnnotation("Relational:MaxIdentifierLength", 128);
    
                SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);
    
                modelBuilder.Entity("StudentProjectManagement.Models.CommitteeMember", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<Guid>("CommitteeId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<Guid>("LecturerId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("MemberRole")
                            .IsRequired()
                            .HasMaxLength(50)
                            .HasColumnType("nvarchar(50)");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("CommitteeId");
    
                        b.HasIndex("LecturerId");
    
                        b.ToTable("CommitteeMembers", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.DefenseCommittee", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("DefenseDate")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<string>("Location")
                            .HasMaxLength(200)
                            .HasColumnType("nvarchar(200)");
    
                        b.Property<string>("Name")
                            .IsRequired()
                            .HasMaxLength(200)
                            .HasColumnType("nvarchar(200)");
    
                        b.Property<string>("Note")
                            .HasMaxLength(500)
                            .HasColumnType("nvarchar(500)");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.ToTable("DefenseCommittees", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.DefenseSlot", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<Guid>("CommitteeId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<string>("Room")
                            .HasMaxLength(100)
                            .HasColumnType("nvarchar(100)");
    
                        b.Property<DateTimeOffset>("ScheduledTime")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<string>("Status")
                            .IsRequired()
                            .HasMaxLength(50)
                            .HasColumnType("nvarchar(50)");
    
                        b.Property<Guid>("TopicRegistrationId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("CommitteeId");
    
                        b.HasIndex("TopicRegistrationId");
    
                        b.ToTable("DefenseSlots", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Department", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("Code")
                            .IsRequired()
                            .HasMaxLength(50)
                            .HasColumnType("nvarchar(50)");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<string>("Description")
                            .HasColumnType("nvarchar(max)");
    
                        b.Property<string>("HeadLecturerName")
                            .HasMaxLength(150)
                            .HasColumnType("nvarchar(150)");
    
                        b.Property<bool>("IsActive")
                            .HasColumnType("bit");
    
                        b.Property<string>("Name")
                            .IsRequired()
                            .HasMaxLength(150)
                            .HasColumnType("nvarchar(150)");
    
                        b.HasKey("Id");
    
                        b.ToTable("Departments", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.EvaluationCriteria", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("Description")
                            .HasMaxLength(500)
                            .HasColumnType("nvarchar(500)");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<double>("MaxScore")
                            .HasColumnType("float");
    
                        b.Property<string>("Name")
                            .IsRequired()
                            .HasMaxLength(200)
                            .HasColumnType("nvarchar(200)");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<double>("Weight")
                            .HasColumnType("float");
    
                        b.HasKey("Id");
    
                        b.ToTable("EvaluationCriteria", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Grade", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("Comment")
                            .HasMaxLength(1000)
                            .HasColumnType("nvarchar(1000)");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("EvaluationType")
                            .IsRequired()
                            .ValueGeneratedOnAdd()
                            .HasMaxLength(50)
                            .HasColumnType("nvarchar(50)")
                            .HasDefaultValue("Supervisor");
    
                        b.Property<Guid>("GradedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<bool>("IsLocked")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("bit")
                            .HasDefaultValue(false);
    
                        b.Property<Guid>("TopicRegistrationId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<double>("TotalScore")
                            .HasColumnType("float");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("GradedBy");
    
                        b.HasIndex("TopicRegistrationId");
    
                        b.ToTable("Grades", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.GradeDetail", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("Comment")
                            .HasMaxLength(500)
                            .HasColumnType("nvarchar(500)");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<Guid>("CriteriaId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<Guid>("GradeId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<double>("Score")
                            .HasColumnType("float");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("CriteriaId");
    
                        b.HasIndex("GradeId");
    
                        b.ToTable("GradeDetails", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Milestone", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("Deadline")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<string>("Description")
                            .HasMaxLength(1000)
                            .HasColumnType("nvarchar(1000)");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<string>("Title")
                            .IsRequired()
                            .HasMaxLength(250)
                            .HasColumnType("nvarchar(250)");
    
                        b.Property<Guid>("TopicId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<int>("Type")
                            .HasColumnType("int");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("TopicId", "Type")
                            .IsUnique()
                            .HasFilter("[IsDeleted] = 0");
    
                        b.ToTable("Milestones", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Role", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("Description")
                            .HasMaxLength(200)
                            .HasColumnType("nvarchar(200)");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<string>("Name")
                            .IsRequired()
                            .HasMaxLength(50)
                            .HasColumnType("nvarchar(50)");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("Name")
                            .IsUnique();
    
                        b.ToTable("Roles", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Submission", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<Guid>("MilestoneId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("Note")
                            .HasMaxLength(1000)
                            .HasColumnType("nvarchar(1000)");
    
                        b.Property<string>("ReviewNotes")
                            .HasMaxLength(1000)
                            .HasColumnType("nvarchar(1000)");
    
                        b.Property<DateTimeOffset?>("ReviewedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("ReviewedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<int>("Status")
                            .HasColumnType("int");
    
                        b.Property<Guid>("StudentId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("SubmissionUrl")
                            .IsRequired()
                            .HasMaxLength(1000)
                            .HasColumnType("nvarchar(1000)");
    
                        b.Property<DateTimeOffset>("SubmittedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("StudentId");
    
                        b.HasIndex("MilestoneId", "StudentId")
                            .IsUnique()
                            .HasFilter("[IsDeleted] = 0");
    
                        b.ToTable("Submissions", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Topic", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<int>("CurrentSlots")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("int")
                            .HasDefaultValue(0);
    
                        b.Property<string>("Description")
                            .IsRequired()
                            .HasColumnType("nvarchar(max)");
    
                        b.Property<string>("Domain")
                            .IsRequired()
                            .HasMaxLength(100)
                            .HasColumnType("nvarchar(100)");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<bool>("IsStudentProposal")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("bit")
                            .HasDefaultValue(false);
    
                        b.Property<string>("Major")
                            .IsRequired()
                            .HasMaxLength(50)
                            .HasColumnType("nvarchar(50)");
    
                        b.Property<int>("MaxSlots")
                            .HasColumnType("int");
    
                        b.Property<Guid?>("ProposedByStudentId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<int>("Status")
                            .HasColumnType("int");
    
                        b.Property<Guid>("SupervisorId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<string>("Title")
                            .IsRequired()
                            .HasMaxLength(250)
                            .HasColumnType("nvarchar(250)");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("ProposedByStudentId");
    
                        b.HasIndex("SupervisorId");
    
                        b.ToTable("Topics", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.TopicRegistration", b =>
                    {
                        b.Property<Guid>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("CreatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("CreatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<bool>("IsDeleted")
                            .HasColumnType("bit");
    
                        b.Property<string>("ProposalUrl")
                            .IsRequired()
                            .HasMaxLength(1000)
                            .HasColumnType("nvarchar(1000)");
    
                        b.Property<string>("ReviewNotes")
                            .HasMaxLength(1000)
                            .HasColumnType("nvarchar(1000)");
    
                        b.Property<int>("Status")
                            .HasColumnType("int");
    
                        b.Property<Guid>("StudentId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<Guid>("TopicId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset?>("UpdatedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.Property<Guid?>("UpdatedBy")
                            .HasColumnType("uniqueidentifier");
    
                        b.HasKey("Id");
    
                        b.HasIndex("StudentId");
    
                        b.HasIndex("TopicId");
    
                        b.ToTable("TopicRegistrations", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.User", b =>
                    {
                        b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
                        b.Property<global::StudentProjectManagement.Models.AccountStatus>("AccountStatus").IsRequired().HasConversion<string>().HasMaxLength(30).HasColumnType("nvarchar(30)").HasDefaultValue(global::StudentProjectManagement.Models.AccountStatus.Active).HasSentinel((global::StudentProjectManagement.Models.AccountStatus)0);
                        b.Property<DateTimeOffset?>("ApprovedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("ApprovedByUserId").HasColumnType("uniqueidentifier");
                        b.Property<global::StudentProjectManagement.Models.ApprovalStatus>("ApprovalStatus").IsRequired().HasConversion<string>().HasMaxLength(30).HasColumnType("nvarchar(30)").HasDefaultValue(global::StudentProjectManagement.Models.ApprovalStatus.Approved).HasSentinel((global::StudentProjectManagement.Models.ApprovalStatus)0);
                        b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("CreatedBy").HasColumnType("uniqueidentifier");
                        b.Property<string>("Department").HasColumnType("nvarchar(max)");
                        b.Property<string>("Email").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
                        b.Property<global::StudentProjectManagement.Models.EmailVerificationStatus>("EmailVerificationStatus").IsRequired().HasConversion<string>().HasMaxLength(30).HasColumnType("nvarchar(30)").HasDefaultValue(global::StudentProjectManagement.Models.EmailVerificationStatus.Verified).HasSentinel((global::StudentProjectManagement.Models.EmailVerificationStatus)0);
                        b.Property<string>("FullName").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
                        b.Property<bool>("IsDeleted").HasColumnType("bit");
                        b.Property<string>("NormalizedEmail").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
                        b.Property<string>("PasswordHash").HasMaxLength(500).HasColumnType("nvarchar(500)");
                        b.Property<string>("RejectionReason").HasMaxLength(1000).HasColumnType("nvarchar(1000)");
                        b.Property<DateTimeOffset?>("RefreshTokenExpiresAt").HasColumnType("datetimeoffset");
                        b.Property<string>("RefreshTokenHash").HasMaxLength(64).HasColumnType("nvarchar(64)");
                        b.Property<Guid>("TokenVersion").HasColumnType("uniqueidentifier").HasDefaultValueSql("NEWID()");
                        b.Property<string>("RequestedRole").HasMaxLength(50).HasColumnType("nvarchar(50)");
                        b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("UpdatedBy").HasColumnType("uniqueidentifier");
                        b.Property<Guid?>("UniversityId").HasColumnType("uniqueidentifier");
                        b.HasKey("Id");
                        b.HasIndex("AccountStatus");
                        b.HasIndex("ApprovedByUserId");
                        b.HasIndex("NormalizedEmail").IsUnique();
                        b.HasIndex("UniversityId", "ApprovalStatus");
                        b.ToTable("Users", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.UserRoleAssignment", b =>
                    {
                        b.Property<Guid>("UserId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<Guid>("RoleId")
                            .HasColumnType("uniqueidentifier");
    
                        b.Property<DateTimeOffset>("AssignedAt")
                            .HasColumnType("datetimeoffset");
    
                        b.HasKey("UserId", "RoleId");
    
                        b.HasIndex("RoleId");
    
                        b.ToTable("UserRoles", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.CommitteeMember", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.DefenseCommittee", "Committee")
                            .WithMany("Members")
                            .HasForeignKey("CommitteeId")
                            .OnDelete(DeleteBehavior.Cascade)
                            .IsRequired();
    
                        b.HasOne("StudentProjectManagement.Models.User", "Lecturer")
                            .WithMany()
                            .HasForeignKey("LecturerId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.Navigation("Committee");
    
                        b.Navigation("Lecturer");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.DefenseSlot", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.DefenseCommittee", "Committee")
                            .WithMany("Slots")
                            .HasForeignKey("CommitteeId")
                            .OnDelete(DeleteBehavior.Cascade)
                            .IsRequired();
    
                        b.HasOne("StudentProjectManagement.Models.TopicRegistration", "TopicRegistration")
                            .WithMany()
                            .HasForeignKey("TopicRegistrationId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.Navigation("Committee");
    
                        b.Navigation("TopicRegistration");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Grade", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.User", "Grader")
                            .WithMany()
                            .HasForeignKey("GradedBy")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.HasOne("StudentProjectManagement.Models.TopicRegistration", "TopicRegistration")
                            .WithMany()
                            .HasForeignKey("TopicRegistrationId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.Navigation("Grader");
    
                        b.Navigation("TopicRegistration");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.GradeDetail", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.EvaluationCriteria", "Criteria")
                            .WithMany("GradeDetails")
                            .HasForeignKey("CriteriaId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.HasOne("StudentProjectManagement.Models.Grade", "Grade")
                            .WithMany("Details")
                            .HasForeignKey("GradeId")
                            .OnDelete(DeleteBehavior.Cascade)
                            .IsRequired();
    
                        b.Navigation("Criteria");
    
                        b.Navigation("Grade");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Milestone", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.Topic", "Topic")
                            .WithMany()
                            .HasForeignKey("TopicId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.Navigation("Topic");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Submission", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.Milestone", "Milestone")
                            .WithMany("Submissions")
                            .HasForeignKey("MilestoneId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.HasOne("StudentProjectManagement.Models.User", "Student")
                            .WithMany()
                            .HasForeignKey("StudentId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.Navigation("Milestone");
    
                        b.Navigation("Student");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Topic", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.User", "ProposedByStudent")
                            .WithMany()
                            .HasForeignKey("ProposedByStudentId")
                            .OnDelete(DeleteBehavior.Restrict);
    
                        b.HasOne("StudentProjectManagement.Models.User", "Supervisor")
                            .WithMany()
                            .HasForeignKey("SupervisorId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.Navigation("ProposedByStudent");
    
                        b.Navigation("Supervisor");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.TopicRegistration", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.User", "Student")
                            .WithMany()
                            .HasForeignKey("StudentId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.HasOne("StudentProjectManagement.Models.Topic", "Topic")
                            .WithMany("Registrations")
                            .HasForeignKey("TopicId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.Navigation("Student");
    
                        b.Navigation("Topic");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.UserRoleAssignment", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.Role", "Role")
                            .WithMany("UserRoles")
                            .HasForeignKey("RoleId")
                            .OnDelete(DeleteBehavior.Restrict)
                            .IsRequired();
    
                        b.HasOne("StudentProjectManagement.Models.User", "User")
                            .WithMany("UserRoles")
                            .HasForeignKey("UserId")
                            .OnDelete(DeleteBehavior.Cascade)
                            .IsRequired();
    
                        b.Navigation("Role");
    
                        b.Navigation("User");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.DefenseCommittee", b =>
                    {
                        b.Navigation("Members");
    
                        b.Navigation("Slots");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.EvaluationCriteria", b =>
                    {
                        b.Navigation("GradeDetails");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Grade", b =>
                    {
                        b.Navigation("Details");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Milestone", b =>
                    {
                        b.Navigation("Submissions");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Role", b =>
                    {
                        b.Navigation("UserRoles");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.Topic", b =>
                    {
                        b.Navigation("Registrations");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.User", b =>
                    {
                        b.Navigation("UserRoles");
                    });
                modelBuilder.Entity("StudentProjectManagement.Models.University", b =>
                    {
                        b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
                        b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("CreatedBy").HasColumnType("uniqueidentifier");
                        b.Property<bool>("IsActive").ValueGeneratedOnAdd().HasColumnType("bit").HasDefaultValue(true);
                        b.Property<bool>("IsDeleted").HasColumnType("bit");
                        b.Property<string>("Name").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
                        b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("UpdatedBy").HasColumnType("uniqueidentifier");
                        b.HasKey("Id");
                        b.HasIndex("Name");
                        b.ToTable("Universities", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.UniversityEmailDomain", b =>
                    {
                        b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
                        b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("CreatedBy").HasColumnType("uniqueidentifier");
                        b.Property<string>("Domain").IsRequired().HasMaxLength(255).HasColumnType("nvarchar(255)");
                        b.Property<bool>("IsActive").ValueGeneratedOnAdd().HasColumnType("bit").HasDefaultValue(true);
                        b.Property<bool>("IsDeleted").HasColumnType("bit");
                        b.Property<string>("NormalizedDomain").IsRequired().HasMaxLength(255).HasColumnType("nvarchar(255)");
                        b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("UpdatedBy").HasColumnType("uniqueidentifier");
                        b.Property<Guid>("UniversityId").HasColumnType("uniqueidentifier");
                        b.HasKey("Id");
                        b.HasIndex("NormalizedDomain").IsUnique().HasFilter("[IsDeleted] = 0");
                        b.HasIndex("UniversityId");
                        b.ToTable("UniversityEmailDomains", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.OneTimePassword", b =>
                    {
                        b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
                        b.Property<string>("CodeHash").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
                        b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("CreatedBy").HasColumnType("uniqueidentifier");
                        b.Property<DateTimeOffset?>("ConsumedAt").HasColumnType("datetimeoffset");
                        b.Property<string>("Email").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
                        b.Property<DateTimeOffset>("ExpiresAt").HasColumnType("datetimeoffset");
                        b.Property<int>("FailedAttempts").ValueGeneratedOnAdd().HasColumnType("int").HasDefaultValue(0);
                        b.Property<bool>("IsDeleted").HasColumnType("bit");
                        b.Property<DateTimeOffset?>("InvalidatedAt").HasColumnType("datetimeoffset");
                        b.Property<int>("MaxAttempts").ValueGeneratedOnAdd().HasColumnType("int").HasDefaultValue(5);
                        b.Property<string>("NormalizedEmail").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
                        b.Property<global::StudentProjectManagement.Models.OtpPurpose>("Purpose").IsRequired().HasConversion<string>().HasMaxLength(50).HasColumnType("nvarchar(50)");
                        b.Property<DateTimeOffset>("ResendAvailableAt").HasColumnType("datetimeoffset");
                        b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("UpdatedBy").HasColumnType("uniqueidentifier");
                        b.Property<Guid?>("UniversityId").HasColumnType("uniqueidentifier");
                        b.Property<Guid?>("UserId").HasColumnType("uniqueidentifier");
                        b.HasKey("Id");
                        b.HasIndex("ExpiresAt");
                        b.HasIndex("NormalizedEmail", "Purpose");
                        b.HasIndex("UniversityId");
                        b.HasIndex("UserId");
                        b.ToTable("OneTimePasswords", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.UserExternalLogin", b =>
                    {
                        b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
                        b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("CreatedBy").HasColumnType("uniqueidentifier");
                        b.Property<string>("Provider").IsRequired().HasMaxLength(50).HasColumnType("nvarchar(50)");
                        b.Property<string>("ProviderEmail").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
                        b.Property<string>("ProviderSubject").IsRequired().HasMaxLength(255).HasColumnType("nvarchar(255)");
                        b.Property<bool>("IsDeleted").HasColumnType("bit");
                        b.Property<bool>("IsEmailVerified").HasColumnType("bit");
                        b.Property<DateTimeOffset?>("LastUsedAt").HasColumnType("datetimeoffset");
                        b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("UpdatedBy").HasColumnType("uniqueidentifier");
                        b.Property<Guid>("UserId").HasColumnType("uniqueidentifier");
                        b.HasKey("Id");
                        b.HasIndex("Provider", "ProviderSubject").IsUnique();
                        b.HasIndex("UserId");
                        b.ToTable("UserExternalLogins", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.AccountApprovalHistory", b =>
                    {
                        b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
                        b.Property<global::StudentProjectManagement.Models.ApprovalHistoryAction>("Action").IsRequired().HasConversion<string>().HasMaxLength(30).HasColumnType("nvarchar(30)");
                        b.Property<Guid?>("ActorUserId").HasColumnType("uniqueidentifier");
                        b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("CreatedBy").HasColumnType("uniqueidentifier");
                        b.Property<bool>("IsDeleted").HasColumnType("bit");
                        b.Property<global::StudentProjectManagement.Models.ApprovalStatus?>("NewApprovalStatus").HasConversion<string>().HasMaxLength(30).HasColumnType("nvarchar(30)");
                        b.Property<string>("NewRole").HasMaxLength(50).HasColumnType("nvarchar(50)");
                        b.Property<string>("Notes").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
                        b.Property<global::StudentProjectManagement.Models.ApprovalStatus?>("PreviousApprovalStatus").HasConversion<string>().HasMaxLength(30).HasColumnType("nvarchar(30)");
                        b.Property<string>("PreviousRole").HasMaxLength(50).HasColumnType("nvarchar(50)");
                        b.Property<string>("RejectionReason").HasMaxLength(1000).HasColumnType("nvarchar(1000)");
                        b.Property<string>("RequestedRole").HasMaxLength(50).HasColumnType("nvarchar(50)");
                        b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("UpdatedBy").HasColumnType("uniqueidentifier");
                        b.Property<Guid>("UserId").HasColumnType("uniqueidentifier");
                        b.HasKey("Id");
                        b.HasIndex("ActorUserId");
                        b.HasIndex("UserId", "CreatedAt");
                        b.ToTable("AccountApprovalHistories", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.AuditLog", b =>
                    {
                        b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
                        b.Property<string>("Action").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
                        b.Property<Guid?>("ActorUserId").HasColumnType("uniqueidentifier");
                        b.Property<string>("AfterData").HasColumnType("nvarchar(max)");
                        b.Property<string>("BeforeData").HasColumnType("nvarchar(max)");
                        b.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("CreatedBy").HasColumnType("uniqueidentifier");
                        b.Property<Guid?>("EntityId").HasColumnType("uniqueidentifier");
                        b.Property<string>("EntityName").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
                        b.Property<string>("IpAddress").HasMaxLength(64).HasColumnType("nvarchar(64)");
                        b.Property<bool>("IsDeleted").HasColumnType("bit");
                        b.Property<DateTimeOffset?>("UpdatedAt").HasColumnType("datetimeoffset");
                        b.Property<Guid?>("UpdatedBy").HasColumnType("uniqueidentifier");
                        b.Property<string>("UserAgent").HasMaxLength(512).HasColumnType("nvarchar(512)");
                        b.HasKey("Id");
                        b.HasIndex("ActorUserId", "CreatedAt");
                        b.HasIndex("EntityName", "EntityId", "CreatedAt");
                        b.ToTable("AuditLogs", (string)null);
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.UniversityEmailDomain", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.University", "University")
                            .WithMany("EmailDomains").HasForeignKey("UniversityId")
                            .OnDelete(DeleteBehavior.Restrict).IsRequired();
                        b.Navigation("University");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.OneTimePassword", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.University", "University")
                            .WithMany().HasForeignKey("UniversityId").OnDelete(DeleteBehavior.SetNull);
                        b.HasOne("StudentProjectManagement.Models.User", "User")
                            .WithMany("OneTimePasswords").HasForeignKey("UserId").OnDelete(DeleteBehavior.SetNull);
                        b.Navigation("University");
                        b.Navigation("User");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.UserExternalLogin", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.User", "User")
                            .WithMany("ExternalLogins").HasForeignKey("UserId")
                            .OnDelete(DeleteBehavior.Cascade).IsRequired();
                        b.Navigation("User");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.AccountApprovalHistory", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.User", "ActorUser")
                            .WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
                        b.HasOne("StudentProjectManagement.Models.User", "User")
                            .WithMany("ApprovalHistory").HasForeignKey("UserId")
                            .OnDelete(DeleteBehavior.Restrict).IsRequired();
                        b.Navigation("ActorUser");
                        b.Navigation("User");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.AuditLog", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.User", "ActorUser")
                            .WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
                        b.Navigation("ActorUser");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.User", b =>
                    {
                        b.HasOne("StudentProjectManagement.Models.User", "ApprovedByUser")
                            .WithMany().HasForeignKey("ApprovedByUserId")
                            .OnDelete(DeleteBehavior.NoAction);
                        b.HasOne("StudentProjectManagement.Models.University", "University")
                            .WithMany("Users").HasForeignKey("UniversityId")
                            .OnDelete(DeleteBehavior.Restrict);
                        b.Navigation("ApprovedByUser");
                        b.Navigation("University");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.User", b =>
                    {
                        b.Navigation("ApprovalHistory");
                        b.Navigation("ApprovedByUser");
                        b.Navigation("ExternalLogins");
                        b.Navigation("OneTimePasswords");
                        b.Navigation("University");
                        b.Navigation("UserRoles");
                    });
    
                modelBuilder.Entity("StudentProjectManagement.Models.University", b =>
                    {
                        b.Navigation("EmailDomains");
                        b.Navigation("Users");
                    });
    
    #pragma warning restore 612, 618
            
    }
}
